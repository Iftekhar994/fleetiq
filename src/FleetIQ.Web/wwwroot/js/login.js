document.getElementById('toggle-password')?.addEventListener('click', function () {
    const password = document.getElementById('Password');
    const show = password.type === 'password';
    password.type = show ? 'text' : 'password';
    this.setAttribute('aria-pressed', String(show));
    this.textContent = show ? 'Hide password' : 'Show password';
});
