(function () {
    'use strict';
    const tabs = document.getElementById('qa-observation-tabs');
    if (!tabs) return;
    tabs.bindChecking = function ({ host, openDetail }, selector) {
        const grid = host.querySelector(selector);
        const search = host.querySelector('[data-observation-search]');
        tabs.paginate(grid, search, 'observations');
        grid.addEventListener('click', event => {
            const button = event.target.closest('[data-observation-id]');
            if (button) openDetail(button.dataset.observationId);
        });
    };
})();
