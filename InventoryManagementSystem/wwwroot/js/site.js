// Inventory Management System - Site JavaScript

// ===== Theme Toggle =====
(function() {
    var themeToggle = document.getElementById('themeToggle');
    if (!themeToggle) return;

    function setTheme(theme) {
        document.documentElement.setAttribute('data-bs-theme', theme);
        document.cookie = 'theme=' + theme + ';path=/;max-age=31536000';
        var icon = themeToggle.querySelector('i');
        if (icon) {
            icon.className = theme === 'dark' ? 'bi bi-sun-fill' : 'bi bi-moon-fill';
        }
        // Also notify server
        fetch('/Account/SetTheme?theme=' + theme, { method: 'POST' }).catch(function(){});
    }

    themeToggle.addEventListener('click', function(e) {
        e.preventDefault();
        var current = document.documentElement.getAttribute('data-bs-theme') || 'light';
        setTheme(current === 'dark' ? 'light' : 'dark');
    });

    // Set initial icon
    var currentTheme = document.documentElement.getAttribute('data-bs-theme') || 'light';
    var icon = themeToggle.querySelector('i');
    if (icon) {
        icon.className = currentTheme === 'dark' ? 'bi bi-sun-fill' : 'bi bi-moon-fill';
    }
})();

// ===== Language Switcher =====
document.querySelectorAll('.lang-switch').forEach(function(el) {
    el.addEventListener('click', function(e) {
        e.preventDefault();
        var culture = this.dataset.culture;
        document.cookie = '.AspNetCore.Culture=c=' + culture + '|uic=' + culture + ';path=/;max-age=31536000';
        fetch('/Account/SetLanguage?culture=' + culture, { method: 'POST' })
            .then(function() { window.location.reload(); })
            .catch(function() { window.location.reload(); });
    });
});

// ===== Clickable Table Rows =====
document.querySelectorAll('.clickable-row').forEach(function(row) {
    row.addEventListener('click', function(e) {
        if (e.target.tagName === 'A' || e.target.tagName === 'BUTTON' || e.target.closest('a') || e.target.closest('button') || e.target.closest('form')) return;
        var href = this.dataset.href;
        if (href) window.location.href = href;
    });
});

// ===== Sortable Tables =====
document.querySelectorAll('.sortable').forEach(function(th) {
    th.addEventListener('click', function() {
        var table = this.closest('table');
        var tbody = table.querySelector('tbody');
        var rows = Array.from(tbody.querySelectorAll('tr'));
        var colIndex = Array.from(this.parentNode.children).indexOf(this);
        var asc = !this.classList.contains('sort-asc');

        // Reset all headers
        this.parentNode.querySelectorAll('.sortable').forEach(function(h) {
            h.classList.remove('sort-asc', 'sort-desc');
        });
        this.classList.add(asc ? 'sort-asc' : 'sort-desc');

        rows.sort(function(a, b) {
            var aCell = a.children[colIndex];
            var bCell = b.children[colIndex];
            var aVal = (aCell && aCell.dataset.value) || (aCell && aCell.textContent.trim()) || '';
            var bVal = (bCell && bCell.dataset.value) || (bCell && bCell.textContent.trim()) || '';

            // Try numeric sort
            var aNum = parseFloat(aVal);
            var bNum = parseFloat(bVal);
            if (!isNaN(aNum) && !isNaN(bNum)) {
                return asc ? aNum - bNum : bNum - aNum;
            }
            return asc ? aVal.localeCompare(bVal) : bVal.localeCompare(aVal);
        });

        rows.forEach(function(row) { tbody.appendChild(row); });
    });
});

// ===== Drag and Drop for Fields and ID Elements =====
function initDragAndDrop(containerSelector, reorderUrl, inventoryId) {
    var container = document.querySelector(containerSelector);
    if (!container) return;

    var dragging = null;

    container.querySelectorAll('.bi-grip-vertical').forEach(function(grip) {
        var item = grip.closest('[data-id]');
        if (!item) return;
        item.draggable = true;

        item.addEventListener('dragstart', function(e) {
            dragging = this;
            this.style.opacity = '0.5';
            e.dataTransfer.effectAllowed = 'move';
        });

        item.addEventListener('dragend', function() {
            this.style.opacity = '1';
            dragging = null;
        });

        item.addEventListener('dragover', function(e) {
            e.preventDefault();
            e.dataTransfer.dropEffect = 'move';
        });

        item.addEventListener('drop', function(e) {
            e.preventDefault();
            if (dragging && dragging !== this) {
                var items = Array.from(container.querySelectorAll('[data-id]'));
                var fromIndex = items.indexOf(dragging);
                var toIndex = items.indexOf(this);
                if (fromIndex < toIndex) {
                    this.after(dragging);
                } else {
                    this.before(dragging);
                }
                // Save new order
                var ids = Array.from(container.querySelectorAll('[data-id]')).map(function(el) {
                    return parseInt(el.dataset.id);
                });
                fetch(reorderUrl + '?inventoryId=' + inventoryId, {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json' },
                    body: JSON.stringify(ids)
                });
            }
        });
    });
}

// Initialize drag and drop if elements exist
var inventoryIdMatch = window.location.pathname.match(/\/Inventory\/Details\/(\d+)/);
if (inventoryIdMatch) {
    var invId = inventoryIdMatch[1];
    initDragAndDrop('#fieldsList', '/Inventory/ReorderFields', invId);
    initDragAndDrop('#idElementsList', '/Inventory/ReorderIdElements', invId);
}

// ===== ID Element Type Visibility =====
var idTypeSelect = document.getElementById('idElementType');
if (idTypeSelect) {
    function toggleFixedText() {
        var group = document.getElementById('fixedTextGroup');
        if (group) {
            group.style.display = idTypeSelect.value === 'FixedText' ? '' : 'none';
        }
    }
    idTypeSelect.addEventListener('change', toggleFixedText);
    toggleFixedText();
}
