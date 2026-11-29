(function () {
    var container = document.getElementById('signalr-toast-container');
    if (!container || typeof signalR === 'undefined') return;

    var connection = new signalR.HubConnectionBuilder()
        .withUrl('/tallerHub')
        .withAutomaticReconnect()
        .build();

    connection.on('OtActualizada', function (data) {
        var toast = document.createElement('div');
        toast.className = 'bg-white border-l-4 border-primary shadow-lg rounded-xl p-4 mb-3 flex items-start justify-between gap-3 max-w-sm';

        var body = document.createElement('div');
        body.className = 'text-sm';

        var title = document.createElement('p');
        title.className = 'font-bold text-gray-800';
        title.textContent = 'OT #' + data.otId + ' actualizada';

        var detail = document.createElement('p');
        detail.className = 'text-gray-600 text-xs mt-0.5';
        detail.textContent = (data.patente ? data.patente + ' · ' : '') + data.estado + (data.empleado ? ' (' + data.empleado + ')' : '');

        var refresh = document.createElement('button');
        refresh.type = 'button';
        refresh.className = 'mt-2 text-xs font-semibold text-primary hover:underline';
        refresh.textContent = 'Actualizar panel';
        refresh.addEventListener('click', function () { window.location.reload(); });

        body.appendChild(title);
        body.appendChild(detail);
        body.appendChild(refresh);

        var closeBtn = document.createElement('button');
        closeBtn.type = 'button';
        closeBtn.className = 'text-gray-400 hover:text-gray-600 text-lg leading-none';
        closeBtn.setAttribute('aria-label', 'Cerrar notificación');
        closeBtn.textContent = '×';
        closeBtn.addEventListener('click', function () { toast.remove(); });

        toast.appendChild(body);
        toast.appendChild(closeBtn);
        container.appendChild(toast);
    });

    connection.start().catch(function (err) {
        console.warn('SignalR no pudo conectar:', err);
    });
})();
