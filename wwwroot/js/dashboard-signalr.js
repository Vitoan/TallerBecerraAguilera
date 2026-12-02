// shortcut: historial de notificaciones vive en sessionStorage (se limpia al cerrar la pestaña); migrar a tabla BD si se requiere persistencia entre dispositivos.
(function () {
    var root = document.getElementById('signalr-notif-root');
    var toastContainer = document.getElementById('signalr-toast-container');
    var panel = document.getElementById('signalr-notif-panel');
    var listEl = document.getElementById('signalr-notif-list');
    var bellBtn = document.getElementById('signalr-bell-btn');
    var badgeEl = document.getElementById('signalr-bell-badge');
    var clearBtn = document.getElementById('signalr-notif-clear');

    if (!root || !toastContainer || !panel || !listEl || !bellBtn || !badgeEl || typeof signalR === 'undefined') return;

    var STORAGE_KEY = 'taller_admin_notifs_v1';
    var MAX_ITEMS = 15;

    function loadState() {
        try {
            var raw = sessionStorage.getItem(STORAGE_KEY);
            if (!raw) return { unread: 0, items: [] };
            var parsed = JSON.parse(raw);
            return {
                unread: Number(parsed.unread) || 0,
                items: Array.isArray(parsed.items) ? parsed.items : []
            };
        } catch (_) {
            return { unread: 0, items: [] };
        }
    }

    function saveState(state) {
        try {
            sessionStorage.setItem(STORAGE_KEY, JSON.stringify(state));
        } catch (_) { }
    }

    var state = loadState();

    function buildDetailText(item) {
        return (item.patente ? item.patente + ' · ' : '') + item.estado + (item.empleado ? ' (' + item.empleado + ')' : '');
    }

    function renderBadge() {
        if (state.unread > 0) {
            badgeEl.textContent = state.unread > 99 ? '99+' : String(state.unread);
            badgeEl.classList.remove('hidden');
        } else {
            badgeEl.textContent = '0';
            badgeEl.classList.add('hidden');
        }
    }

    function renderList() {
        listEl.textContent = '';

        if (state.items.length === 0) {
            var empty = document.createElement('p');
            empty.className = 'text-xs text-gray-400 text-center py-6 px-4';
            empty.textContent = 'Sin notificaciones recientes.';
            listEl.appendChild(empty);
            return;
        }

        state.items.forEach(function (item) {
            var link = document.createElement('a');
            link.href = '/OrdenTrabajo/Details/' + encodeURIComponent(String(item.otId));
            link.className = 'block px-4 py-3 border-b border-gray-100 hover:bg-gray-50 transition-colors no-underline';

            var row = document.createElement('div');
            row.className = 'flex items-center justify-between gap-2';

            var title = document.createElement('span');
            title.className = 'text-xs font-bold text-gray-800';
            title.textContent = 'OT #' + item.otId + ' actualizada';

            var time = document.createElement('span');
            time.className = 'text-xs text-gray-400';
            time.textContent = item.hora || '';

            row.appendChild(title);
            row.appendChild(time);

            var detail = document.createElement('p');
            detail.className = 'text-xs text-gray-600 mt-0.5';
            detail.textContent = buildDetailText(item);

            link.appendChild(row);
            link.appendChild(detail);
            listEl.appendChild(link);
        });
    }

    function showToast(item) {
        var toast = document.createElement('div');
        toast.className = 'bg-white border-l-4 border-primary shadow-lg rounded-xl p-3 mb-2 flex items-start justify-between gap-3';
        toast.style.width = '20rem';
        toast.style.maxWidth = 'calc(100vw - 2rem)';

        var link = document.createElement('a');
        link.href = '/OrdenTrabajo/Details/' + encodeURIComponent(String(item.otId));
        link.className = 'text-sm flex-1 no-underline';

        var title = document.createElement('p');
        title.className = 'font-bold text-gray-800';
        title.textContent = 'OT #' + item.otId + ' actualizada';

        var detail = document.createElement('p');
        detail.className = 'text-gray-600 text-xs mt-0.5';
        detail.textContent = buildDetailText(item);

        link.appendChild(title);
        link.appendChild(detail);

        var closeBtn = document.createElement('button');
        closeBtn.type = 'button';
        closeBtn.className = 'text-gray-400 hover:text-gray-600 text-lg leading-none bg-transparent border-0 p-0 cursor-pointer';
        closeBtn.setAttribute('aria-label', 'Cerrar notificación');
        closeBtn.textContent = '×';
        closeBtn.addEventListener('click', function () { toast.remove(); });

        toast.appendChild(link);
        toast.appendChild(closeBtn);
        toastContainer.appendChild(toast);

        setTimeout(function () { toast.remove(); }, 5000);
    }

    function setPanelOpen(open) {
        panel.classList.toggle('hidden', !open);
        bellBtn.setAttribute('aria-expanded', open ? 'true' : 'false');
        if (open && state.unread > 0) {
            state.unread = 0;
            saveState(state);
            renderBadge();
        }
    }

    bellBtn.addEventListener('click', function () {
        setPanelOpen(panel.classList.contains('hidden'));
    });

    if (clearBtn) {
        clearBtn.addEventListener('click', function () {
            state = { unread: 0, items: [] };
            saveState(state);
            renderBadge();
            renderList();
        });
    }

    document.addEventListener('click', function (e) {
        if (!panel.classList.contains('hidden') && !root.contains(e.target)) {
            setPanelOpen(false);
        }
    });

    document.addEventListener('keydown', function (e) {
        if (e.key === 'Escape' && !panel.classList.contains('hidden')) {
            setPanelOpen(false);
        }
    });

    renderBadge();
    renderList();

    var connection = new signalR.HubConnectionBuilder()
        .withUrl('/tallerHub')
        .withAutomaticReconnect()
        .build();

    connection.on('OtActualizada', function (data) {
        var now = new Date();
        var hh = String(now.getHours()).padStart(2, '0');
        var mm = String(now.getMinutes()).padStart(2, '0');

        var item = {
            otId: Number(data.otId) || 0,
            patente: data.patente ? String(data.patente) : '',
            estado: data.estado ? String(data.estado) : '',
            empleado: data.empleado ? String(data.empleado) : '',
            hora: hh + ':' + mm
        };

        state.items.unshift(item);
        if (state.items.length > MAX_ITEMS) state.items.length = MAX_ITEMS;
        if (panel.classList.contains('hidden')) state.unread += 1;

        saveState(state);
        renderBadge();
        renderList();
        showToast(item);
    });

    connection.start().catch(function (err) {
        console.warn('SignalR no pudo conectar:', err);
    });
})();
