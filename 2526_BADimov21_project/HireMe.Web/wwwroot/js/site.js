// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Custom Confirmation Modal
let confirmCallback = null;

function showConfirmModal(message, callback) {
    const modal = new bootstrap.Modal(document.getElementById('confirmModal'));
    document.getElementById('confirmModalBody').textContent = message;
    confirmCallback = callback;
    modal.show();
}

// Initialize Bootstrap Dropdowns
function initializeDropdowns() {
    if (typeof bootstrap !== 'undefined') {
        const dropdownToggleList = [].slice.call(document.querySelectorAll('[data-bs-toggle="dropdown"]'));
        dropdownToggleList.map(function (dropdownToggleEl) {
            return new bootstrap.Dropdown(dropdownToggleEl);
        });
    }
}

// Handle confirm button click
document.addEventListener('DOMContentLoaded', function() {
    // Initialize dropdowns
    initializeDropdowns();

    const confirmBtn = document.getElementById('confirmModalOk');
    if (confirmBtn) {
        confirmBtn.addEventListener('click', function() {
            if (typeof bootstrap !== 'undefined') {
                const modal = bootstrap.Modal.getInstance(document.getElementById('confirmModal'));
                modal.hide();
                if (confirmCallback) {
                    confirmCallback();
                    confirmCallback = null;
                }
            }
        });
    }

    // Handle forms with data-confirm attribute
    document.querySelectorAll('form[data-confirm]').forEach(function(form) {
        form.addEventListener('submit', function(e) {
            e.preventDefault();
            const message = this.getAttribute('data-confirm');
            showConfirmModal(message, function() {
                form.submit();
            });
        });
    });

    document.querySelectorAll('.material-filter-toggle[data-bs-target]').forEach(function(toggleButton) {
        const targetSelector = toggleButton.getAttribute('data-bs-target');
        const collapseEl = targetSelector ? document.querySelector(targetSelector) : null;
        const toggleText = toggleButton.querySelector('.filter-toggle-text');

        if (!collapseEl || !toggleText) {
            return;
        }

        const updateToggleText = function(isExpanded) {
            toggleText.textContent = isExpanded ? 'Скрий допълнителните филтри' : 'Покажи допълнителни филтри';
        };

        updateToggleText(collapseEl.classList.contains('show'));

        collapseEl.addEventListener('shown.bs.collapse', function() {
            updateToggleText(true);
        });

        collapseEl.addEventListener('hidden.bs.collapse', function() {
            updateToggleText(false);
        });
    });
});

