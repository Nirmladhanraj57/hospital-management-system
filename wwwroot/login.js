document.addEventListener('DOMContentLoaded', async () => {
    await redirectIfAlreadySignedIn();
    bindLoginForm();
    bindDemoAccounts();
});

async function redirectIfAlreadySignedIn() {
    try {
        const res = await fetch('/api/auth/me');
        if (!res.ok) return;
        const me = await res.json();
        if (me.authenticated) {
            window.location.replace('/');
        }
    } catch (err) {
        console.error(err);
    }
}

function bindLoginForm() {
    const form = document.getElementById('login-form');
    const submitBtn = document.getElementById('login-submit');

    form.addEventListener('submit', async (e) => {
        e.preventDefault();
        hideAlert();

        const username = document.getElementById('username').value.trim();
        const password = document.getElementById('password').value;
        const rememberMe = document.getElementById('rememberMe').checked;

        submitBtn.disabled = true;
        submitBtn.textContent = 'Signing in...';

        try {
            const res = await fetch('/api/auth/login', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ username, password, rememberMe })
            });

            const data = await res.json();
            if (!res.ok || !data.success) {
                showAlert(data.message || 'Invalid username or password.');
                return;
            }

            window.location.replace('/');
        } catch (err) {
            console.error(err);
            showAlert('Unable to reach the C# backend. Make sure the server is running.');
        } finally {
            submitBtn.disabled = false;
            submitBtn.textContent = 'Sign in';
        }
    });
}

function bindDemoAccounts() {
    document.querySelectorAll('.login-demo-btn').forEach(btn => {
        btn.addEventListener('click', () => {
            document.getElementById('username').value = btn.dataset.user;
            document.getElementById('password').value = btn.dataset.pass;
            document.getElementById('username').focus();
        });
    });
}

function showAlert(message) {
    const alert = document.getElementById('login-alert');
    alert.hidden = false;
    alert.textContent = message;
}

function hideAlert() {
    const alert = document.getElementById('login-alert');
    alert.hidden = true;
    alert.textContent = '';
}
