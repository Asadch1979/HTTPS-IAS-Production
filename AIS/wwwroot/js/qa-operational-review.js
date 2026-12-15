(function () {
    'use strict';
    const root = document.getElementById('qa-workspace');
    const el = id => root.querySelector('#qa-' + id);
    const tabs = el('observation-tabs'), results = el('results'), status = el('status');
    const dialog = el('dialog'), detail = el('detail'), message = el('dialog-status');
    let pageRequest, detailRequest, parent, record, previous, observation, mode;

    tabs.paginate = function (grid, search, noun) {
        const rows = Array.from(grid.tBodies[0].rows);
        const pager = document.createElement('div');
        const back = document.createElement('button'), next = document.createElement('button');
        const count = document.createElement('span');
        back.type = next.type = 'button';
        back.className = next.className = 'btn btn-outline-secondary m-1';
        back.textContent = 'Previous';
        next.textContent = 'Next';
        pager.append(back, count, next);
        grid.after(pager);
        let page = 0;
        function draw() {
            const term = search.value.toLowerCase();
            const filtered = rows.filter(row => row.textContent.toLowerCase().includes(term));
            const pages = Math.max(1, Math.ceil(filtered.length / 25));
            page = Math.min(page, pages - 1);
            rows.forEach(row => row.hidden = true);
            filtered.slice(page * 25, page * 25 + 25).forEach(row => row.hidden = false);
            count.textContent = ' ' + filtered.length + ' ' + noun + ' · Page ' + (page + 1) + ' of ' + pages + ' ';
            back.disabled = page === 0;
            next.disabled = page === pages - 1;
        }
        search.addEventListener('input', () => { page = 0; draw(); });
        back.onclick = () => { page--; draw(); };
        next.onclick = () => { page++; draw(); };
        draw();
    };

    function closeDetail() {
        detailRequest?.abort();
        dialog.close();
        detail.replaceChildren();
        parent = record = previous = observation = null;
        el('back').hidden = true;
        message.textContent = '';
    }

    function reset() {
        pageRequest?.abort();
        closeDetail();
        results.replaceChildren();
        tabs.hidden = true;
        mode = null;
    }

    async function fetchReview(action, args, signal, download = false) {
        const endpoint = root.querySelector('[data-qa-endpoint="' + action + '"]').value;
        const parameters = new URLSearchParams({
            cluster: el('cluster').value, period: el('period').value, engagement: el('engagement').value, ...args
        });
        const post = ['Transactions', 'Documents', 'Document'].includes(action);
        const options = { signal, credentials: 'same-origin', headers: { 'X-Requested-With': 'XMLHttpRequest' } };
        if (post) {
            parameters.set('__RequestVerificationToken', root.querySelector('input[name="__RequestVerificationToken"]').value);
            options.method = 'POST';
            options.body = parameters;
        }
        const response = await fetch(post ? endpoint : endpoint + '?' + parameters, options);
        const type = response.headers.get('Content-Type') || '';
        if (response.status === 403) throw new Error('You do not have permission for this record.');
        if (response.redirected || !response.ok) throw new Error('Record unavailable. Check your session and access.');
        if (download) {
            if (!type.includes('application/octet-stream')) throw new Error('File unavailable.');
            const blob = await response.blob();
            if (signal.aborted) return;
            const link = document.createElement('a');
            link.href = URL.createObjectURL(blob);
            const disposition = response.headers.get('Content-Disposition') || '';
            link.download = disposition.match(/audit-document\.(pdf|png|jpg)/i)?.[0] || 'audit-document.bin';
            link.click();
            setTimeout(() => URL.revokeObjectURL(link.href), 60000);
            return;
        }
        if (!type.includes('text/html')) throw new Error('Unexpected review response.');
        const page = new DOMParser().parseFromString(await response.text(), 'text/html');
        const fragment = page.body.firstElementChild;
        if (!fragment?.matches('[data-qa-fragment]') || fragment.nextElementSibling)
            throw new Error('Review unavailable. Reload your session.');
        return fragment;
    }

    async function showDetail(action, args, nested = false, download = false) {
        detailRequest?.abort();
        detailRequest = new AbortController();
        const { signal } = detailRequest;
        if (!dialog.open) dialog.showModal();
        message.textContent = 'Loading…';
        try {
            const content = await fetchReview(action, args, signal, download);
            if (signal.aborted) return;
            message.textContent = '';
            if (download) return;
            if (nested) previous = detail.firstElementChild;
            el('back').hidden = !nested;
            detail.replaceChildren(content);
            const search = content.querySelector('[data-record-search]');
            if (search) content.querySelectorAll('table').forEach(table => tabs.paginate(table, search, 'records'));
            dialog.scrollTop = 0;
        } catch (error) {
            if (!signal.aborted) message.textContent = error.message;
        }
    }

    el('close').onclick = closeDetail;
    dialog.addEventListener('cancel', event => { event.preventDefault(); closeDetail(); });
    el('back').onclick = () => {
        detailRequest?.abort();
        detail.replaceChildren(previous);
        previous = record = null;
        message.textContent = '';
        el('back').hidden = true;
    };
    detail.addEventListener('click', event => {
        const button = event.target.closest('button');
        if (!button) return;
        if (button.dataset.evidence && observation) {
            showDetail(mode + 'Evidence', { observation, fileId: button.dataset.evidence }, false, true);
        } else if (button.dataset.document && record) {
            showDetail('Document', { ...record, document: button.dataset.document }, false, true);
        } else if (button.dataset.record && parent) {
            const item = button.closest('[data-account],[data-loan]').dataset;
            record = { ...parent, ...(item.loan ? { loan: item.loan } : { account: item.account }) };
            showDetail(button.dataset.record, record, true);
        }
    });
    results.addEventListener('click', event => {
        const button = event.target.closest('button[data-sample],button[data-report]');
        if (!button) return;
        const { sample, report } = button.dataset;
        parent = sample ? { sample } : { report };
        showDetail(sample ? 'SampleDetails' : 'ExceptionDetails', parent);
    });

    async function open(step, tab, chooseSource) {
        reset();
        const checking = step === 'Observations';
        tabs.hidden = !checking;
        if (checking) {
            tab = tab || tabs.querySelector('[data-observation-tab]');
            if (!tab) { status.textContent = 'No checking page is authorized for this account.'; return; }
            mode = tab.dataset.observationTab;
            tabs.querySelectorAll('button').forEach(item => {
                item.classList.toggle('active', item === tab);
                item.setAttribute('aria-pressed', String(item === tab));
            });
        }
        const engagement = el('engagement').value;
        pageRequest = new AbortController();
        const { signal } = pageRequest;
        status.textContent = 'Loading…';
        try {
            const content = await fetchReview(checking ? mode + 'Observations' : step, {}, signal);
            if (signal.aborted) return;
            results.replaceChildren(content);
            if (checking) {
                await tabs.initializeChecking(tab.dataset.boStep, engagement, content, id => {
                    if (signal.aborted || !chooseSource(id)) return;
                    observation = id;
                    showDetail(mode + 'Details', { observation });
                });
            }
            if (!signal.aborted) status.textContent = 'Read-only original audit records';
        } catch (error) {
            if (!signal.aborted) { results.replaceChildren(); status.textContent = error.message; }
        }
    }
    root.operationalReview = { reset, open };
})();
