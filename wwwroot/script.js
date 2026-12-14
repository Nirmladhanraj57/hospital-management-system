// =========================================================================
// CAREPOINT HOSPITAL MANAGEMENT SYSTEM - FRONTEND JAVASCRIPT
// Communicates with C# ASP.NET Core Backend via REST API (fetch)
// =========================================================================

// Global cache for registered patients
let registeredPatients = [];
let currentSection = 'dashboard';

document.addEventListener('DOMContentLoaded', async () => {
    const originalFetch = window.fetch.bind(window);
    window.fetch = async (...args) => {
        const res = await originalFetch(...args);
        const requestUrl = String(args[0] || '');
        if (res.status === 401 && !requestUrl.includes('/api/auth/')) {
            window.location.replace('/login.html');
        }
        return res;
    };

    const session = await ensureAuthenticated();
    if (!session) return;

    initNavigation();
    initHashRouting();
    loadDashboardStats();
    loadPatients();
    loadBeds();
    loadAppointments();
    loadVisitHistory();
});

async function ensureAuthenticated() {
    try {
        const res = await fetch('/api/auth/me');
        if (!res.ok) {
            window.location.replace('/login.html');
            return null;
        }

        const me = await res.json();
        if (!me.authenticated) {
            window.location.replace('/login.html');
            return null;
        }

        const chip = document.getElementById('current-user-chip');
        if (chip) {
            chip.textContent = `${me.displayName} · ${me.role}`;
        }
        return me;
    } catch (err) {
        console.error(err);
        window.location.replace('/login.html');
        return null;
    }
}

async function logout() {
    try {
        await fetch('/api/auth/logout', { method: 'POST' });
    } catch (err) {
        console.error(err);
    } finally {
        window.location.replace('/login.html');
    }
}

// =========================================================================
// 1. NAVIGATION & ROUTING
// =========================================================================
function initNavigation() {
    const navItems = document.querySelectorAll('.sidebar-nav .nav-item');
    navItems.forEach(item => {
        item.addEventListener('click', (e) => {
            const section = item.getAttribute('data-section');
            if (section) {
                switchSection(section);
            }
        });
    });
}

function initHashRouting() {
    const hash = window.location.hash.replace('#', '');
    if (hash) {
        switchSection(hash);
    }
}

function switchSection(sectionId) {
    const targetSection = document.getElementById(`section-${sectionId}`);
    if (!targetSection) return;

    // Update Nav Active state
    document.querySelectorAll('.sidebar-nav .nav-item').forEach(item => {
        item.classList.toggle('active', item.getAttribute('data-section') === sectionId);
    });

    // Update Section Visibility
    document.querySelectorAll('.page-section').forEach(sec => {
        sec.classList.remove('active');
    });
    targetSection.classList.add('active');

    currentSection = sectionId;
    window.location.hash = sectionId;

    // Update Topbar Title
    const titles = {
        'dashboard': { title: 'Hospital Overview', desc: 'Real-time status of beds, appointments, and patient registration' },
        'patients': { title: 'Patient Management', desc: 'Register patients with unique ID checks and input validation' },
        'beds': { title: 'Bed Management (Bed[20])', desc: 'Manage fixed 20-bed array with direct O(1) indexing' },
        'appointments': { title: 'Appointment Queue (FIFO)', desc: 'First-In First-Out scheduling and consultation service' },
        'search': { title: 'Patient Searching', desc: 'Manual Linear Search O(n) vs. Binary Search O(log n)' },
        'sort': { title: 'Patient Sorting Algorithms', desc: 'Pure Insertion, Selection, and Bubble Sort implementations' },
        'history': { title: 'Visit History (Singly Linked List)', desc: 'Dynamic patient visit history with O(1) Head Insertion' },
        'performance': { title: 'Performance Testing Suite', desc: 'Real Stopwatch execution timings for 100, 1,000, and 5,000 records' },
        'complexity': { title: 'Time Complexity Analysis', desc: 'Theoretical Big-O analysis of hospital operations and data structures' }
    };

    if (titles[sectionId]) {
        document.getElementById('page-title').textContent = titles[sectionId].title;
        document.getElementById('page-desc').textContent = titles[sectionId].desc;
    }

    // Lazy load section specific data
    refreshCurrentSection();
}

function refreshCurrentSection() {
    loadDashboardStats();
    if (currentSection === 'patients') loadPatients();
    else if (currentSection === 'beds') loadBeds();
    else if (currentSection === 'appointments') loadAppointments();
    else if (currentSection === 'history') loadVisitHistory();
}

// =========================================================================
// 2. DASHBOARD OVERVIEW & STATS
// =========================================================================
async function loadDashboardStats() {
    try {
        const res = await fetch('/api/dashboard/stats');
        if (!res.ok) throw new Error('Failed to load dashboard stats');
        const stats = await res.json();

        // Update Counter Numbers
        document.getElementById('stat-total-patients').textContent = stats.totalPatients;
        document.getElementById('stat-avail-beds').textContent = stats.availableBeds;
        document.getElementById('stat-occ-beds').textContent = stats.occupiedBeds;
        document.getElementById('stat-waiting-queue').textContent = stats.waitingAppointments;
        document.getElementById('stat-completed-visits').textContent = stats.completedVisits;

        // Update Badges in Sidebar
        document.getElementById('badge-beds').textContent = `${stats.availableBeds} free`;
        document.getElementById('badge-queue').textContent = stats.waitingAppointments;

        // Render Mini Bed Grid on Dashboard
        renderMiniBedGrid(stats.totalBeds, stats.occupiedBeds);

        // Render Quick Queue Spotlight
        loadQuickQueueSpotlight();
    } catch (err) {
        console.error(err);
    }
}

async function renderMiniBedGrid() {
    try {
        const res = await fetch('/api/beds');
        if (!res.ok) return;
        const beds = await res.json();

        const container = document.getElementById('mini-bed-grid');
        container.innerHTML = '';

        beds.forEach(bed => {
            const box = document.createElement('div');
            box.className = `mini-bed-box ${bed.isOccupied ? 'occ' : 'avail'}`;
            box.title = `Bed #${bed.bedNumber}: ${bed.isOccupied ? `Occupied by ${bed.assignedPatientName}` : 'Available'}`;
            box.textContent = bed.bedNumber;
            container.appendChild(box);
        });
    } catch (e) {
        console.error(e);
    }
}

async function loadQuickQueueSpotlight() {
    const card = document.getElementById('quick-queue-card');
    try {
        const res = await fetch('/api/appointments');
        const list = await res.json();

        if (!list || list.length === 0) {
            card.innerHTML = `
                <div class="empty-icon" style="font-size: 2rem;">☕</div>
                <h4 style="color: var(--primary-navy); margin-bottom: 4px;">No Patients Waiting</h4>
                <p class="text-muted" style="font-size: 0.85rem;">All appointments have been served. Queue is clear!</p>
            `;
        } else {
            const next = list[0];
            card.innerHTML = `
                <div style="font-size: 0.8rem; font-weight: 700; color: var(--success); text-transform: uppercase;">
                    Next in Line (Front of Queue)
                </div>
                <h3 style="color: var(--primary-navy); margin: 6px 0;">${escapeHtml(next.patientName)}</h3>
                <p style="font-size: 0.85rem; color: var(--text-muted);">
                    ID: #${next.patientId} &bull; ${escapeHtml(next.department)}
                </p>
                <div style="margin-top: 14px;">
                    <button class="btn btn-sm btn-success" onclick="handleServeNext()">Serve Now (Dequeue)</button>
                </div>
            `;
        }
    } catch (e) {
        card.innerHTML = '<p class="text-muted">Error loading queue spotlight.</p>';
    }
}

// =========================================================================
// 3. PATIENT MANAGEMENT
// =========================================================================
async function loadPatients() {
    try {
        const res = await fetch('/api/patients');
        if (!res.ok) throw new Error('Failed to fetch patients');
        registeredPatients = await res.json();

        // Update badge
        document.getElementById('patients-count-badge').textContent = `${registeredPatients.length} patients`;

        // Render table
        const tbody = document.getElementById('patients-tbody');
        tbody.innerHTML = '';

        if (registeredPatients.length === 0) {
            tbody.innerHTML = '<tr><td colspan="6" class="text-center text-muted">No patients registered yet.</td></tr>';
            return;
        }

        registeredPatients.forEach(p => {
            const tr = document.createElement('tr');
            tr.innerHTML = `
                <td><strong>#${p.patientId}</strong></td>
                <td><strong>${escapeHtml(p.name)}</strong></td>
                <td>${p.age} yrs</td>
                <td><code>${escapeHtml(p.contact)}</code></td>
                <td><span style="font-size: 0.8rem; color: var(--text-muted);">${escapeHtml(p.basicVisitDetails)}</span></td>
                <td>
                    <button class="btn btn-sm btn-outline" onclick="prefillAppointment(${p.patientId})">Book Appt</button>
                </td>
            `;
            tbody.appendChild(tr);
        });

        // Update patient dropdowns in Bed & Appointment forms
        updatePatientSelectDropdowns();
    } catch (err) {
        console.error(err);
        showToast('Error loading patient list', 'error');
    }
}

function updatePatientSelectDropdowns() {
    const bedSelect = document.getElementById('bed-patient-select');
    const apptSelect = document.getElementById('appt-patient-select');

    if (bedSelect) {
        bedSelect.innerHTML = '<option value="">Select registered patient...</option>';
        registeredPatients.forEach(p => {
            const opt = document.createElement('option');
            opt.value = p.patientId;
            opt.textContent = `#${p.patientId} - ${p.name} (${p.age} yrs)`;
            bedSelect.appendChild(opt);
        });
    }

    if (apptSelect) {
        apptSelect.innerHTML = '<option value="">Choose registered patient...</option>';
        registeredPatients.forEach(p => {
            const opt = document.createElement('option');
            opt.value = p.patientId;
            opt.textContent = `#${p.patientId} - ${p.name}`;
            apptSelect.appendChild(opt);
        });
    }
}

async function handlePatientRegistration(event) {
    event.preventDefault();

    const id = parseInt(document.getElementById('p-id').value);
    const name = document.getElementById('p-name').value.trim();
    const age = parseInt(document.getElementById('p-age').value);
    const contact = document.getElementById('p-contact').value.trim();
    const details = document.getElementById('p-details').value.trim();

    // Frontend validation
    if (isNaN(id) || id <= 0) {
        showToast('Please enter a valid positive Patient ID number.', 'error');
        return;
    }
    if (!name) {
        showToast('Patient name cannot be empty.', 'error');
        return;
    }
    if (isNaN(age) || age <= 0 || age > 130) {
        showToast('Please enter a valid age between 1 and 130.', 'error');
        return;
    }
    if (!contact) {
        showToast('Contact number is required.', 'error');
        return;
    }

    try {
        const response = await fetch('/api/patients', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({
                patientId: id,
                name: name,
                age: age,
                contact: contact,
                basicVisitDetails: details
            })
        });

        const data = await response.json();

        if (response.ok && data.success) {
            showToast(data.message, 'success');
            document.getElementById('patient-form').reset();
            loadPatients();
            loadDashboardStats();
        } else {
            showToast(data.message || 'Registration rejected.', 'error');
        }
    } catch (err) {
        console.error(err);
        showToast('Network error while registering patient.', 'error');
    }
}

function prefillAppointment(patientId) {
    switchSection('appointments');
    const select = document.getElementById('appt-patient-select');
    if (select) {
        select.value = patientId;
    }
}

// =========================================================================
// 4. BED MANAGEMENT (Fixed Array 20 Beds)
// =========================================================================
async function loadBeds() {
    try {
        const res = await fetch('/api/beds');
        if (!res.ok) throw new Error('Failed to fetch beds');
        const beds = await res.json();

        const grid = document.getElementById('beds-full-grid');
        grid.innerHTML = '';

        beds.forEach(bed => {
            const card = document.createElement('div');
            card.className = `bed-card ${bed.isOccupied ? 'occupied' : 'available'}`;

            card.innerHTML = `
                <div class="bed-number-badge">Bed #${bed.bedNumber}</div>
                <div class="bed-status-pill">${bed.isOccupied ? 'Occupied' : 'Available'}</div>
                <div class="bed-patient-info">
                    ${bed.isOccupied 
                        ? `<strong>${escapeHtml(bed.assignedPatientName)}</strong><br><small>Patient ID #${bed.assignedPatientId}</small>`
                        : '<span class="text-muted">Empty & Sanitized</span>'
                    }
                </div>
                ${bed.isOccupied 
                    ? `<button class="btn btn-sm btn-warning bed-release-btn" onclick="directReleaseBed(${bed.bedNumber})">Release</button>`
                    : `<button class="btn btn-sm btn-outline bed-release-btn" disabled style="opacity: 0.4;">Vacant</button>`
                }
            `;
            grid.appendChild(card);
        });
    } catch (err) {
        console.error(err);
        showToast('Error loading bed grid', 'error');
    }
}

async function handleAllocateBed() {
    const select = document.getElementById('bed-patient-select');
    const patientId = parseInt(select.value);

    if (isNaN(patientId) || patientId <= 0) {
        showToast('Please select a registered patient to allocate a bed.', 'error');
        return;
    }

    try {
        const response = await fetch('/api/beds/allocate', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ patientId: patientId })
        });

        const data = await response.json();

        if (response.ok && data.success) {
            showToast(data.message, 'success');
            select.value = '';
            loadBeds();
            loadDashboardStats();
            loadVisitHistory();
        } else {
            showToast(data.message || 'Bed allocation failed.', 'error');
        }
    } catch (err) {
        console.error(err);
        showToast('Network error while allocating bed.', 'error');
    }
}

async function handleReleaseBed() {
    const input = document.getElementById('bed-release-input');
    const bedNumber = parseInt(input.value);

    if (isNaN(bedNumber) || bedNumber < 1 || bedNumber > 20) {
        showToast('Please enter a valid Bed Number between 1 and 20.', 'error');
        return;
    }

    await directReleaseBed(bedNumber);
    input.value = '';
}

async function directReleaseBed(bedNumber) {
    try {
        const response = await fetch('/api/beds/release', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ bedNumber: bedNumber })
        });

        const data = await response.json();

        if (response.ok && data.success) {
            showToast(data.message, 'success');
            loadBeds();
            loadDashboardStats();
            loadVisitHistory();
        } else {
            showToast(data.message || 'Failed to release bed.', 'error');
        }
    } catch (err) {
        console.error(err);
        showToast('Network error while releasing bed.', 'error');
    }
}

// =========================================================================
// 5. APPOINTMENTS (FIFO Queue)
// =========================================================================
async function loadAppointments() {
    try {
        const res = await fetch('/api/appointments');
        if (!res.ok) throw new Error('Failed to load appointments');
        const queue = await res.json();

        const timeline = document.getElementById('queue-timeline');
        const emptyMsg = document.getElementById('queue-empty-msg');
        timeline.innerHTML = '';

        if (!queue || queue.length === 0) {
            emptyMsg.style.display = 'block';
            return;
        }

        emptyMsg.style.display = 'none';

        queue.forEach((appt, index) => {
            const item = document.createElement('div');
            item.className = 'queue-item';

            const timeStr = new Date(appt.appointmentTime).toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' });

            item.innerHTML = `
                <div class="queue-pos-badge">#${index + 1}</div>
                <div class="queue-details">
                    <div class="queue-patient-name">${escapeHtml(appt.patientName)}</div>
                    <div class="queue-dept">Appt #${appt.appointmentId} &bull; ${escapeHtml(appt.department)} &bull; Patient ID: #${appt.patientId}</div>
                </div>
                <div class="queue-time">${timeStr}</div>
            `;
            timeline.appendChild(item);
        });
    } catch (err) {
        console.error(err);
        showToast('Error loading appointment queue', 'error');
    }
}

async function handleBookAppointment(event) {
    event.preventDefault();

    const patientId = parseInt(document.getElementById('appt-patient-select').value);
    const department = document.getElementById('appt-dept').value;
    const timeVal = document.getElementById('appt-time').value;

    if (isNaN(patientId) || patientId <= 0) {
        showToast('Please select a registered patient.', 'error');
        return;
    }

    try {
        const response = await fetch('/api/appointments/book', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({
                patientId: patientId,
                department: department,
                appointmentTime: timeVal ? new Date(timeVal).toISOString() : null
            })
        });

        const data = await response.json();

        if (response.ok && data.success) {
            showToast(data.message, 'success');
            document.getElementById('appointment-form').reset();
            loadAppointments();
            loadDashboardStats();
        } else {
            showToast(data.message || 'Failed to book appointment.', 'error');
        }
    } catch (err) {
        console.error(err);
        showToast('Network error booking appointment.', 'error');
    }
}

async function handleServeNext() {
    try {
        const response = await fetch('/api/appointments/serve', {
            method: 'POST'
        });

        const data = await response.json();

        if (response.ok && data.success) {
            showToast(data.message, 'success');
            loadAppointments();
            loadDashboardStats();
            loadVisitHistory();
        } else {
            showToast(data.message || 'No patient to serve.', 'error');
        }
    } catch (err) {
        console.error(err);
        showToast('Network error serving appointment.', 'error');
    }
}

// =========================================================================
// 6. PATIENT SEARCHING (Linear vs Binary)
// =========================================================================
async function handleLinearSearch() {
    const radioType = document.querySelector('input[name="linear-type"]:checked').value;
    const query = document.getElementById('linear-query').value.trim();
    const resultBox = document.getElementById('linear-results');

    if (!query) {
        showToast('Please enter a search query.', 'error');
        return;
    }

    try {
        resultBox.innerHTML = '<span class="placeholder-text">Searching sequentially through memory...</span>';

        const res = await fetch(`/api/search/linear?type=${encodeURIComponent(radioType)}&query=${encodeURIComponent(query)}`);
        const data = await res.json();

        if (!data.success) {
            resultBox.innerHTML = `<div class="result-card-missing"><strong>Error:</strong> ${escapeHtml(data.message)}</div>`;
            return;
        }

        if (radioType === 'id') {
            if (data.found && data.result) {
                const p = data.result;
                resultBox.innerHTML = `
                    <div class="result-card-found">
                        <div style="font-size: 0.8rem; font-weight: 700; color: var(--success); text-transform: uppercase;">
                            ✓ Patient Found (Linear Search)
                        </div>
                        <h4 style="margin: 4px 0; color: var(--primary-navy);">${escapeHtml(p.name)} (ID: #${p.patientId})</h4>
                        <p style="font-size: 0.85rem; color: var(--text-muted);">
                            Age: ${p.age} yrs | Contact: ${escapeHtml(p.contact)} | Details: ${escapeHtml(p.basicVisitDetails)}
                        </p>
                        <div style="margin-top: 8px; font-size: 0.8rem; font-weight: 600; color: var(--primary-blue);">
                            Comparisons Required: <strong>${data.comparisons}</strong> sequential step(s)
                        </div>
                    </div>
                `;
            } else {
                resultBox.innerHTML = `
                    <div class="result-card-missing">
                        <div style="font-size: 0.8rem; font-weight: 700; color: var(--danger); text-transform: uppercase;">
                            ✕ No Patient Found
                        </div>
                        <p style="font-size: 0.85rem; margin-top: 4px;">
                            No patient matched ID <strong>${escapeHtml(query)}</strong> after examining all registered records.
                        </p>
                        <div style="margin-top: 8px; font-size: 0.8rem; color: var(--text-muted);">
                            Comparisons: <strong>${data.comparisons}</strong>
                        </div>
                    </div>
                `;
            }
        } else {
            // Search by Name
            if (data.found && data.results && data.results.length > 0) {
                let html = `
                    <div class="result-card-found">
                        <div style="font-size: 0.8rem; font-weight: 700; color: var(--success); text-transform: uppercase;">
                            ✓ Found ${data.matchCount} Match(es)
                        </div>
                        <ul style="margin: 8px 0 8px 20px; font-size: 0.85rem;">
                `;
                data.results.forEach(p => {
                    html += `<li><strong>${escapeHtml(p.name)}</strong> (ID: #${p.patientId}, Age: ${p.age}) - Contact: ${escapeHtml(p.contact)}</li>`;
                });
                html += `
                        </ul>
                        <div style="font-size: 0.8rem; font-weight: 600; color: var(--primary-blue);">
                            Comparisons Required: <strong>${data.comparisons}</strong> record(s) checked
                        </div>
                    </div>
                `;
                resultBox.innerHTML = html;
            } else {
                resultBox.innerHTML = `
                    <div class="result-card-missing">
                        <div style="font-size: 0.8rem; font-weight: 700; color: var(--danger); text-transform: uppercase;">
                            ✕ No Matching Names
                        </div>
                        <p style="font-size: 0.85rem; margin-top: 4px;">
                            No patient records contained "<strong>${escapeHtml(query)}</strong>".
                        </p>
                        <div style="margin-top: 8px; font-size: 0.8rem; color: var(--text-muted);">
                            Comparisons: <strong>${data.comparisons}</strong>
                        </div>
                    </div>
                `;
            }
        }
    } catch (err) {
        console.error(err);
        resultBox.innerHTML = '<span class="placeholder-text text-danger">Search request failed.</span>';
    }
}

async function handleBinarySearch() {
    const input = document.getElementById('binary-query');
    const id = parseInt(input.value);
    const resultBox = document.getElementById('binary-results');

    if (isNaN(id) || id <= 0) {
        showToast('Please enter a valid Patient ID to search.', 'error');
        return;
    }

    try {
        resultBox.innerHTML = '<span class="placeholder-text">Sorting records by ID and executing binary search...</span>';

        const res = await fetch(`/api/search/binary?id=${id}`);
        const data = await res.json();

        if (data.found && data.result) {
            const p = data.result;
            resultBox.innerHTML = `
                <div class="result-card-found">
                    <div style="font-size: 0.8rem; font-weight: 700; color: var(--success); text-transform: uppercase;">
                        ✓ Patient Found (Binary Search)
                    </div>
                    <h4 style="margin: 4px 0; color: var(--primary-navy);">${escapeHtml(p.name)} (ID: #${p.patientId})</h4>
                    <p style="font-size: 0.85rem; color: var(--text-muted);">
                        Age: ${p.age} yrs | Contact: ${escapeHtml(p.contact)} | Details: ${escapeHtml(p.basicVisitDetails)}
                    </p>
                    <div style="margin-top: 8px; font-size: 0.8rem; font-weight: 600; color: var(--success);">
                        Logarithmic Comparisons: <strong>${data.comparisons}</strong> | Index in Sorted Array: <strong>${data.foundIndexInSortedList}</strong>
                    </div>
                </div>
            `;
        } else {
            resultBox.innerHTML = `
                <div class="result-card-missing">
                    <div style="font-size: 0.8rem; font-weight: 700; color: var(--danger); text-transform: uppercase;">
                        ✕ No Patient Found
                    </div>
                    <p style="font-size: 0.85rem; margin-top: 4px;">
                        Patient ID <strong>${id}</strong> does not exist in the hospital records.
                    </p>
                    <div style="margin-top: 8px; font-size: 0.8rem; color: var(--text-muted);">
                        Logarithmic Comparisons Made: <strong>${data.comparisons}</strong>
                    </div>
                </div>
            `;
        }
    } catch (err) {
        console.error(err);
        resultBox.innerHTML = '<span class="placeholder-text text-danger">Binary search request failed.</span>';
    }
}

// =========================================================================
// 7. PATIENT SORTING (Insertion, Selection, Bubble)
// =========================================================================
async function handleSort(algorithm) {
    try {
        const res = await fetch(`/api/sort?algorithm=${algorithm}`);
        const result = await res.json();

        if (!result.success) {
            showToast(result.message || 'Sorting failed', 'error');
            return;
        }

        // Update titles
        document.getElementById('sort-title').textContent = `Active Sort: ${result.algorithm} - ${result.sortKey}`;
        document.getElementById('sort-desc').textContent = `Theoretical Complexity: ${result.complexity}`;
        document.getElementById('sort-count-badge').textContent = `${result.data.length} records sorted`;

        const thead = document.getElementById('sort-thead');
        const tbody = document.getElementById('sort-tbody');
        tbody.innerHTML = '';

        if (algorithm === 'bubble') {
            // Appointments sort headers
            thead.innerHTML = `
                <tr>
                    <th>Appt ID</th>
                    <th>Patient ID</th>
                    <th>Patient Name</th>
                    <th>Department</th>
                    <th>Scheduled Time (Earliest First)</th>
                    <th>Status</th>
                </tr>
            `;

            if (result.data.length === 0) {
                tbody.innerHTML = '<tr><td colspan="6" class="text-center text-muted">No appointments available to sort.</td></tr>';
                return;
            }

            result.data.forEach(a => {
                const tr = document.createElement('tr');
                tr.innerHTML = `
                    <td><strong>#${a.appointmentId}</strong></td>
                    <td>#${a.patientId}</td>
                    <td><strong>${escapeHtml(a.patientName)}</strong></td>
                    <td>${escapeHtml(a.department)}</td>
                    <td><code>${new Date(a.appointmentTime).toLocaleString()}</code></td>
                    <td><span class="badge-backend">${escapeHtml(a.status)}</span></td>
                `;
                tbody.appendChild(tr);
            });
        } else {
            // Patient sort headers (Insertion or Selection)
            thead.innerHTML = `
                <tr>
                    <th>Patient ID</th>
                    <th>Name</th>
                    <th>Age</th>
                    <th>Contact</th>
                    <th>Visit Details</th>
                </tr>
            `;

            if (result.data.length === 0) {
                tbody.innerHTML = '<tr><td colspan="5" class="text-center text-muted">No patients available to sort.</td></tr>';
                return;
            }

            result.data.forEach(p => {
                const tr = document.createElement('tr');
                tr.innerHTML = `
                    <td><strong>#${p.patientId}</strong></td>
                    <td><strong>${escapeHtml(p.name)}</strong></td>
                    <td>${p.age} yrs</td>
                    <td><code>${escapeHtml(p.contact)}</code></td>
                    <td><span style="font-size: 0.8rem; color: var(--text-muted);">${escapeHtml(p.basicVisitDetails)}</span></td>
                `;
                tbody.appendChild(tr);
            });
        }

        showToast(`${result.algorithm} executed successfully!`, 'success');
    } catch (err) {
        console.error(err);
        showToast('Error executing sorting algorithm', 'error');
    }
}

// =========================================================================
// 8. VISIT HISTORY (Singly Linked List)
// =========================================================================
async function loadVisitHistory() {
    try {
        const res = await fetch('/api/history');
        if (!res.ok) throw new Error('Failed to load visit history');
        const list = await res.json();

        document.getElementById('history-count-badge').textContent = `${list.length} records`;

        const tbody = document.getElementById('history-tbody');
        tbody.innerHTML = '';

        if (!list || list.length === 0) {
            tbody.innerHTML = '<tr><td colspan="6" class="text-center text-muted">No visit history recorded yet.</td></tr>';
            return;
        }

        list.forEach(v => {
            const tr = document.createElement('tr');
            const dateStr = new Date(v.visitDate).toLocaleDateString([], { month: 'short', day: 'numeric', year: 'numeric' });

            tr.innerHTML = `
                <td><strong>#${v.recordId}</strong></td>
                <td>
                    <strong>${escapeHtml(v.patientName)}</strong><br>
                    <small class="text-muted">ID: #${v.patientId}</small>
                </td>
                <td>${escapeHtml(v.doctorName)}</td>
                <td><span style="font-weight: 600; color: var(--primary-navy);">${escapeHtml(v.diagnosis)}</span></td>
                <td>
                    <small style="color: var(--primary-blue); font-weight: 600;">${dateStr}</small><br>
                    <span style="font-size: 0.8rem; color: var(--text-muted);">${escapeHtml(v.dischargeNotes)}</span>
                </td>
                <td>
                    <button class="btn btn-sm btn-danger" onclick="handleDeleteHistory(${v.recordId})">Delete</button>
                </td>
            `;
            tbody.appendChild(tr);
        });
    } catch (err) {
        console.error(err);
    }
}

async function handleAddVisitRecord(event) {
    event.preventDefault();

    const patientId = parseInt(document.getElementById('hist-patient-id').value);
    const doctor = document.getElementById('hist-doctor').value.trim();
    const diagnosis = document.getElementById('hist-diagnosis').value.trim();
    const notes = document.getElementById('hist-notes').value.trim();

    if (isNaN(patientId) || patientId <= 0) {
        showToast('Please enter a valid Patient ID.', 'error');
        return;
    }
    if (!doctor || !diagnosis) {
        showToast('Doctor name and Diagnosis are required.', 'error');
        return;
    }

    try {
        const response = await fetch('/api/history', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({
                patientId: patientId,
                patientName: `Patient #${patientId}`,
                doctorName: doctor,
                diagnosis: diagnosis,
                dischargeNotes: notes
            })
        });

        const data = await response.json();

        if (response.ok && data.success) {
            showToast(data.message, 'success');
            document.getElementById('history-form').reset();
            loadVisitHistory();
            loadDashboardStats();
        } else {
            showToast(data.message || 'Failed to add visit record.', 'error');
        }
    } catch (err) {
        console.error(err);
        showToast('Network error adding visit record.', 'error');
    }
}

async function handleSearchHistory() {
    const input = document.getElementById('hist-search-id');
    const patientId = parseInt(input.value);

    if (isNaN(patientId) || patientId <= 0) {
        showToast('Please enter a valid Patient ID to search history.', 'error');
        return;
    }

    try {
        const res = await fetch(`/api/history/search?patientId=${patientId}`);
        const data = await res.json();

        const tbody = document.getElementById('history-tbody');
        tbody.innerHTML = '';

        if (!data.records || data.records.length === 0) {
            tbody.innerHTML = `<tr><td colspan="6" class="text-center text-muted">No completed visits found for Patient ID #${patientId}.</td></tr>`;
            return;
        }

        data.records.forEach(v => {
            const tr = document.createElement('tr');
            const dateStr = new Date(v.visitDate).toLocaleDateString([], { month: 'short', day: 'numeric', year: 'numeric' });

            tr.innerHTML = `
                <td><strong>#${v.recordId}</strong></td>
                <td>
                    <strong>${escapeHtml(v.patientName)}</strong><br>
                    <small class="text-muted">ID: #${v.patientId}</small>
                </td>
                <td>${escapeHtml(v.doctorName)}</td>
                <td><span style="font-weight: 600; color: var(--primary-navy);">${escapeHtml(v.diagnosis)}</span></td>
                <td>
                    <small style="color: var(--primary-blue); font-weight: 600;">${dateStr}</small><br>
                    <span style="font-size: 0.8rem; color: var(--text-muted);">${escapeHtml(v.dischargeNotes)}</span>
                </td>
                <td>
                    <button class="btn btn-sm btn-danger" onclick="handleDeleteHistory(${v.recordId})">Delete</button>
                </td>
            `;
            tbody.appendChild(tr);
        });

        showToast(`Found ${data.records.length} visit record(s) for Patient #${patientId}.`, 'success');
    } catch (err) {
        console.error(err);
        showToast('Error searching history.', 'error');
    }
}

async function handleDeleteHistory(recordId) {
    if (!confirm(`Are you sure you want to delete Visit Record #${recordId} from the Singly Linked List?`)) {
        return;
    }

    try {
        const res = await fetch(`/api/history/${recordId}`, {
            method: 'DELETE'
        });

        const data = await res.json();

        if (res.ok && data.success) {
            showToast(data.message, 'success');
            loadVisitHistory();
            loadDashboardStats();
        } else {
            showToast(data.message || 'Failed to delete record.', 'error');
        }
    } catch (err) {
        console.error(err);
        showToast('Network error deleting record.', 'error');
    }
}

// =========================================================================
// 9. PERFORMANCE BENCHMARKS (Stopwatch)
// =========================================================================
async function runPerformanceTest() {
    const btn = document.getElementById('btn-run-perf');
    const loading = document.getElementById('perf-loading');
    const resultsContainer = document.getElementById('perf-results-container');

    btn.disabled = true;
    loading.style.display = 'block';
    resultsContainer.style.display = 'none';

    try {
        const res = await fetch('/api/performance/run', {
            method: 'POST'
        });

        if (!res.ok) throw new Error('Benchmark suite execution failed.');
        const report = await res.json();

        // 1. Populate Sorting Results
        const sortTbody = document.getElementById('perf-sorting-tbody');
        sortTbody.innerHTML = '';
        report.sortingResults.forEach(r => {
            const tr = document.createElement('tr');
            let observation = 'Linear behavior on smaller sets';
            if (r.recordCount === 5000) observation = 'Noticeable quadratic O(n²) scaling';
            else if (r.recordCount === 1000) observation = 'Moderate O(n²) curve beginning';

            tr.innerHTML = `
                <td><strong>${r.recordCount.toLocaleString()}</strong></td>
                <td><span class="badge-o">${r.bubbleSortMs.toFixed(3)} ms</span></td>
                <td><span class="badge-o" style="color: var(--primary-blue);">${r.insertionSortMs.toFixed(3)} ms</span></td>
                <td><span class="badge-o">${r.selectionSortMs.toFixed(3)} ms</span></td>
                <td><small class="text-muted">${observation}</small></td>
            `;
            sortTbody.appendChild(tr);
        });

        // 2. Populate Searching Results
        const searchTbody = document.getElementById('perf-searching-tbody');
        searchTbody.innerHTML = '';
        report.searchingResults.forEach(r => {
            const tr = document.createElement('tr');
            const speedup = r.binarySearchMs > 0 ? (r.linearSearchMs / r.binarySearchMs).toFixed(1) + 'x faster' : 'Instantaneous';

            tr.innerHTML = `
                <td><strong>${r.recordCount.toLocaleString()}</strong></td>
                <td><span class="badge-o">${r.linearSearchMs.toFixed(4)} ms</span></td>
                <td><span class="badge-o" style="color: var(--success);">${r.binarySearchMs.toFixed(4)} ms</span></td>
                <td><strong style="color: var(--success);">${speedup}</strong></td>
            `;
            searchTbody.appendChild(tr);
        });

        // 3. Populate Insertion Results
        const insertTbody = document.getElementById('perf-insertion-tbody');
        insertTbody.innerHTML = '';
        report.insertionResults.forEach(r => {
            const tr = document.createElement('tr');
            tr.innerHTML = `
                <td><strong>${r.recordCount.toLocaleString()}</strong></td>
                <td><span class="badge-o" style="color: var(--danger);">${r.arrayInsertFrontMs.toFixed(3)} ms</span></td>
                <td><span class="badge-o" style="color: var(--success);">${r.linkedListInsertHeadMs.toFixed(3)} ms</span></td>
                <td><small class="text-muted">Linked list avoids shifting existing ${r.recordCount.toLocaleString()} elements</small></td>
            `;
            insertTbody.appendChild(tr);
        });

        loading.style.display = 'none';
        resultsContainer.style.display = 'block';
        showToast('Stopwatch performance benchmarks completed successfully!', 'success');
    } catch (err) {
        console.error(err);
        loading.style.display = 'none';
        showToast('Error running performance benchmarks.', 'error');
    } finally {
        btn.disabled = false;
    }
}

// =========================================================================
// UTILITY FUNCTIONS (Toasts, HTML Escaping)
// =========================================================================
function showToast(message, type = 'success') {
    const container = document.getElementById('toast-container');
    const toast = document.createElement('div');
    toast.className = `toast ${type}`;

    const icon = type === 'success' ? '✓' : '⚠';

    toast.innerHTML = `
        <span class="toast-icon">${icon}</span>
        <div class="toast-message">${escapeHtml(message)}</div>
    `;

    container.appendChild(toast);

    setTimeout(() => {
        toast.style.opacity = '0';
        toast.style.transform = 'translateY(10px)';
        setTimeout(() => toast.remove(), 300);
    }, 4000);
}

function escapeHtml(str) {
    if (!str) return '';
    return String(str)
        .replace(/&/g, '&amp;')
        .replace(/</g, '&lt;')
        .replace(/>/g, '&gt;')
        .replace(/"/g, '&quot;')
        .replace(/'/g, '&#039;');
}
