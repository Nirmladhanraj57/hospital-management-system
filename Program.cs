using System;
using System.Collections.Generic;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace HospitalManagementSystem
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Register singleton services so in-memory state is preserved across requests
            builder.Services.AddSingleton<HospitalManager>();
            builder.Services.AddSingleton<PerformanceTester>();
            builder.Services.AddSingleton<AuthService>();

            builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
                .AddCookie(options =>
                {
                    options.Cookie.Name = "CarePoint.Auth";
                    options.Cookie.HttpOnly = true;
                    options.Cookie.SameSite = SameSiteMode.Lax;
                    options.ExpireTimeSpan = TimeSpan.FromHours(8);
                    options.SlidingExpiration = true;
                    options.LoginPath = "/login.html";
                    options.Events.OnRedirectToLogin = context =>
                    {
                        if (context.Request.Path.StartsWithSegments("/api"))
                        {
                            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                            return Task.CompletedTask;
                        }

                        context.Response.Redirect("/login.html");
                        return Task.CompletedTask;
                    };
                });
            builder.Services.AddAuthorization();

            var app = builder.Build();

            app.UseAuthentication();
            app.UseAuthorization();

            // Gate the dashboard and APIs behind login; keep auth pages and styles public
            app.Use(async (context, next) =>
            {
                var path = context.Request.Path;
                var pathValue = path.Value ?? string.Empty;
                bool isPublic =
                    pathValue.Equals("/login.html", StringComparison.OrdinalIgnoreCase) ||
                    pathValue.Equals("/style.css", StringComparison.OrdinalIgnoreCase) ||
                    pathValue.Equals("/login.js", StringComparison.OrdinalIgnoreCase) ||
                    pathValue.Equals("/favicon.ico", StringComparison.OrdinalIgnoreCase) ||
                    path.StartsWithSegments("/api/auth");

                if (!isPublic && !(context.User.Identity?.IsAuthenticated ?? false))
                {
                    if (path.StartsWithSegments("/api"))
                    {
                        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                        await context.Response.WriteAsJsonAsync(new
                        {
                            success = false,
                            message = "Authentication required. Please log in."
                        });
                        return;
                    }

                    context.Response.Redirect("/login.html");
                    return;
                }

                await next();
            });

            // Enable serving static frontend files from wwwroot (index.html, style.css, script.js)
            app.UseDefaultFiles();
            app.UseStaticFiles();

            // =========================================================================
            // 0. AUTHENTICATION APIS
            // =========================================================================
            app.MapPost("/api/auth/login", async (LoginRequest req, AuthService auth, HttpContext http) =>
            {
                var result = auth.Authenticate(req.Username, req.Password);
                if (!result.Success || result.User == null)
                {
                    return Results.BadRequest(new { success = false, message = result.Message });
                }

                var claims = new List<Claim>
                {
                    new Claim(ClaimTypes.Name, result.User.Username),
                    new Claim(ClaimTypes.Role, result.User.Role),
                    new Claim("DisplayName", result.User.DisplayName)
                };

                var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
                var principal = new ClaimsPrincipal(identity);
                var properties = new AuthenticationProperties
                {
                    IsPersistent = req.RememberMe,
                    ExpiresUtc = DateTimeOffset.UtcNow.AddHours(req.RememberMe ? 72 : 8)
                };

                await http.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal, properties);

                return Results.Ok(new
                {
                    success = true,
                    message = result.Message,
                    user = new
                    {
                        username = result.User.Username,
                        displayName = result.User.DisplayName,
                        role = result.User.Role
                    }
                });
            });

            app.MapPost("/api/auth/logout", async (HttpContext http) =>
            {
                await http.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                return Results.Ok(new { success = true, message = "You have been signed out." });
            });

            app.MapGet("/api/auth/me", (HttpContext http) =>
            {
                if (http.User.Identity?.IsAuthenticated != true)
                {
                    return Results.Ok(new { authenticated = false });
                }

                return Results.Ok(new
                {
                    authenticated = true,
                    username = http.User.Identity.Name,
                    displayName = http.User.FindFirst("DisplayName")?.Value ?? http.User.Identity.Name,
                    role = http.User.FindFirst(ClaimTypes.Role)?.Value ?? "Staff"
                });
            });

            // =========================================================================
            // 1. DASHBOARD STATS API
            // =========================================================================
            app.MapGet("/api/dashboard/stats", (HospitalManager manager) =>
            {
                return Results.Ok(manager.GetDashboardStats());
            });

            // =========================================================================
            // 2. PATIENT MANAGEMENT APIS
            // =========================================================================
            // Get all registered patients
            app.MapGet("/api/patients", (HospitalManager manager) =>
            {
                return Results.Ok(manager.GetAllPatients());
            });

            // Register a new patient
            app.MapPost("/api/patients", (PatientRegisterRequest req, HospitalManager manager) =>
            {
                var result = manager.RegisterPatient(req.PatientId, req.Name, req.Age, req.Contact, req.BasicVisitDetails);
                if (!result.Success)
                {
                    return Results.BadRequest(new { success = false, message = result.Message });
                }
                return Results.Ok(new { success = true, message = result.Message, patient = result.Patient });
            });

            // =========================================================================
            // 3. BED MANAGEMENT APIS (Fixed Array of 20 Beds)
            // =========================================================================
            // Get all 20 beds with their occupancy status
            app.MapGet("/api/beds", (HospitalManager manager) =>
            {
                return Results.Ok(manager.GetAllBeds());
            });

            // Allocate the first available bed
            app.MapPost("/api/beds/allocate", (BedAllocateRequest req, HospitalManager manager) =>
            {
                var result = manager.AllocateFirstAvailableBed(req.PatientId);
                if (!result.Success)
                {
                    return Results.BadRequest(new { success = false, message = result.Message });
                }
                return Results.Ok(new { success = true, message = result.Message, bed = result.Bed });
            });

            // Release an occupied bed by Bed Number
            app.MapPost("/api/beds/release", (BedReleaseRequest req, HospitalManager manager) =>
            {
                var result = manager.ReleaseBed(req.BedNumber);
                if (!result.Success)
                {
                    return Results.BadRequest(new { success = false, message = result.Message });
                }
                return Results.Ok(new { success = true, message = result.Message });
            });

            // =========================================================================
            // 4. APPOINTMENT APIS (FIFO Queue)
            // =========================================================================
            // Get all waiting appointments in FIFO queue
            app.MapGet("/api/appointments", (HospitalManager manager) =>
            {
                return Results.Ok(manager.GetWaitingAppointments());
            });

            // Book an appointment (Enqueue)
            app.MapPost("/api/appointments/book", (AppointmentBookRequest req, HospitalManager manager) =>
            {
                var result = manager.BookAppointment(req.PatientId, req.Department, req.AppointmentTime);
                if (!result.Success)
                {
                    return Results.BadRequest(new { success = false, message = result.Message });
                }
                return Results.Ok(new { success = true, message = result.Message, appointment = result.Appointment });
            });

            // Serve the next waiting appointment (Dequeue)
            app.MapPost("/api/appointments/serve", (HospitalManager manager) =>
            {
                var result = manager.ServeNextAppointment();
                if (!result.Success)
                {
                    return Results.BadRequest(new { success = false, message = result.Message });
                }
                return Results.Ok(new { success = true, message = result.Message, served = result.ServedAppointment });
            });

            // =========================================================================
            // 5. SEARCHING APIS (Linear Search & Binary Search)
            // =========================================================================
            // Linear Search by ID or Name
            app.MapGet("/api/search/linear", (string type, string query, HospitalManager manager) =>
            {
                var patients = manager.GetAllPatients();

                if (string.Equals(type, "id", StringComparison.OrdinalIgnoreCase))
                {
                    if (!int.TryParse(query, out int targetId))
                    {
                        return Results.BadRequest(new { success = false, message = "Invalid Patient ID format. Must be an integer." });
                    }

                    var (foundPatient, comparisons) = Algorithms.LinearSearchById(patients, targetId);
                    return Results.Ok(new
                    {
                        success = true,
                        algorithm = "Linear Search",
                        searchType = "By Patient ID",
                        query = targetId,
                        comparisons = comparisons,
                        found = foundPatient != null,
                        result = foundPatient
                    });
                }
                else
                {
                    var (matches, comparisons) = Algorithms.LinearSearchByName(patients, query ?? "");
                    return Results.Ok(new
                    {
                        success = true,
                        algorithm = "Linear Search",
                        searchType = "By Patient Name",
                        query = query,
                        comparisons = comparisons,
                        found = matches.Count > 0,
                        matchCount = matches.Count,
                        results = matches
                    });
                }
            });

            // Binary Search by ID (Pre-sorts data then halves search space)
            app.MapGet("/api/search/binary", (int id, HospitalManager manager) =>
            {
                var patients = manager.GetAllPatients();

                // Step 1: Pre-condition for binary search - sort by PatientId using Insertion Sort
                var sortedPatients = Algorithms.InsertionSortById(patients);

                // Step 2: Execute Binary Search
                var (foundPatient, comparisons, index) = Algorithms.BinarySearchById(sortedPatients, id);

                return Results.Ok(new
                {
                    success = true,
                    algorithm = "Binary Search",
                    query = id,
                    comparisons = comparisons,
                    foundIndexInSortedList = index,
                    found = foundPatient != null,
                    result = foundPatient
                });
            });

            // =========================================================================
            // 6. SORTING APIS (Insertion, Selection, Bubble Sort)
            // =========================================================================
            app.MapGet("/api/sort", (string algorithm, HospitalManager manager) =>
            {
                var patients = manager.GetAllPatients();
                var appointments = manager.GetWaitingAppointments();

                switch (algorithm?.ToLower())
                {
                    case "insertion":
                        var sortedById = Algorithms.InsertionSortById(patients);
                        return Results.Ok(new
                        {
                            success = true,
                            algorithm = "Insertion Sort",
                            sortKey = "Patient ID (Ascending)",
                            complexity = "Best: O(n), Worst: O(n²)",
                            data = sortedById
                        });

                    case "selection":
                        var sortedByName = Algorithms.SelectionSortByName(patients);
                        return Results.Ok(new
                        {
                            success = true,
                            algorithm = "Selection Sort",
                            sortKey = "Patient Name (A to Z)",
                            complexity = "O(n²)",
                            data = sortedByName
                        });

                    case "bubble":
                        var sortedByTime = Algorithms.BubbleSortByAppointmentTime(appointments);
                        return Results.Ok(new
                        {
                            success = true,
                            algorithm = "Bubble Sort with Early Stopping",
                            sortKey = "Appointment Time (Earliest First)",
                            complexity = "Best: O(n), Worst: O(n²)",
                            data = sortedByTime
                        });

                    default:
                        return Results.BadRequest(new { success = false, message = "Unknown algorithm. Use 'insertion', 'selection', or 'bubble'." });
                }
            });

            // =========================================================================
            // 7. VISIT HISTORY APIS (Singly Linked List)
            // =========================================================================
            // Get all completed visit records (Traverses linked list from head)
            app.MapGet("/api/history", (HospitalManager manager) =>
            {
                return Results.Ok(manager.GetAllVisitHistory());
            });

            // Add completed visit record (Inserts at head of linked list - O(1))
            app.MapPost("/api/history", (VisitRecordCreateRequest req, HospitalManager manager) =>
            {
                var patient = manager.GetPatientById(req.PatientId);
                string patientName = patient != null ? patient.Name : req.PatientName;

                var record = manager.AddVisitRecord(req.PatientId, patientName, req.DoctorName, req.Diagnosis, req.DischargeNotes);
                return Results.Ok(new { success = true, message = $"Visit record #{record.RecordId} added to history (inserted at head).", record = record });
            });

            // Search visit history by Patient ID (Traversal - O(n))
            app.MapGet("/api/history/search", (int patientId, HospitalManager manager) =>
            {
                var records = manager.SearchVisitHistoryByPatientId(patientId);
                return Results.Ok(new { success = true, count = records.Count, records = records });
            });

            // Delete visit history record by Record ID (Pointer re-linking - O(n))
            app.MapDelete("/api/history/{id:int}", (int id, HospitalManager manager) =>
            {
                var result = manager.DeleteVisitRecord(id);
                if (!result.Success)
                {
                    return Results.NotFound(new { success = false, message = result.Message });
                }
                return Results.Ok(new { success = true, message = result.Message });
            });

            // =========================================================================
            // 8. PERFORMANCE BENCHMARK API
            // =========================================================================
            app.MapPost("/api/performance/run", (PerformanceTester tester) =>
            {
                var report = tester.RunAllBenchmarks();
                return Results.Ok(report);
            });

            // Start server
            app.Run();
        }
    }

    // =========================================================================
    // DTO REQUEST RECORDS
    // =========================================================================
    public record LoginRequest(string Username, string Password, bool RememberMe = false);
    public record PatientRegisterRequest(int PatientId, string Name, int Age, string Contact, string BasicVisitDetails);
    public record BedAllocateRequest(int PatientId);
    public record BedReleaseRequest(int BedNumber);
    public record AppointmentBookRequest(int PatientId, string Department, DateTime? AppointmentTime);
    public record VisitRecordCreateRequest(int PatientId, string PatientName, string DoctorName, string Diagnosis, string DischargeNotes);
}
