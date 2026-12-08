// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.
document.addEventListener('DOMContentLoaded', function () {

    const toggle = document.getElementById('navToggle');
    const nav = document.getElementById('mainNav');

    if (toggle && nav) {
        toggle.addEventListener('click', function () {
            const isOpen = nav.classList.toggle('is-open');
            toggle.setAttribute('aria-expanded', isOpen ? 'true' : 'false');
            toggle.querySelector('i').className = isOpen ? 'bi bi-x-lg' : 'bi bi-list';
        });
    }

    // Mobile: tap on "Categories" chevron area opens submenu first, second tap navigates
    const dropdown = document.querySelector('.nav-dropdown');
    const dropdownToggle = document.querySelector('.nav-dropdown-toggle');

    if (dropdown && dropdownToggle) {
        dropdownToggle.addEventListener('click', function (e) {
            if (window.matchMedia('(max-width: 960px)').matches && !dropdown.classList.contains('open')) {
                e.preventDefault();
                dropdown.classList.add('open');
            }
        });
    }
});