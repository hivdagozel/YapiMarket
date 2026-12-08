(() => {
    if (document.body.dataset.authenticated !== 'true' || !window.signalR) return;
    const connection = new signalR.HubConnectionBuilder().withUrl('/notificationsHub').withAutomaticReconnect().build();
    const product = document.querySelector('[data-product-id]');
    const order = document.querySelector('[data-order-id]');
    const show = message => {
        const node = document.createElement('div'); node.textContent = message;
        const messages = document.querySelector('#live-messages');
        messages.append(node);
        while (messages.children.length > 3) messages.firstElementChild.remove();
        setTimeout(() => node.remove(), 8000);
    };
    const updateStock = async () => {
        if (!product) return;
        try {
            const response = await fetch(`/Products/Stock/${product.dataset.productId}`);
            if (!response.ok) return;
            const data = await response.json();
            const label = document.querySelector('.detail-stock');
            label.textContent = data.quantity > 0 ? `Stokta · ${data.quantity.toLocaleString('tr-TR')} ${product.dataset.unit}` : 'Stokta yok';
            label.className = `detail-stock ${data.quantity > 0 ? 'available' : 'unavailable'}`;
            const form = document.querySelector('.add-to-cart');
            if (form) { form.querySelector('button[type="submit"]').disabled = data.quantity <= 0; form.querySelector('input[name=quantity]').max = data.quantity; }
        } catch { }
    };
    connection.on('OrderChanged', data => {
        show(data.message);
        if (order && data.orderId.toLowerCase() === order.dataset.orderId.toLowerCase()) location.reload();
    });
    connection.on('AdminOrderChanged', async () => {
        show('Sipariş listesi güncellendi.');
        const table = document.querySelector('[data-admin-orders]');
        if (table) {
            const response = await fetch('/Admin/OrdersTable');
            if (response.ok) table.innerHTML = await response.text();
        }
        if (document.querySelector('[data-admin-dashboard]')) location.reload();
    });
    connection.on('StockChanged', updateStock);
    connection.on('VisitorCount', count => { const label = document.querySelector('#visitor-count'); if (label) label.textContent = count; });
    const join = async () => { if (product) { await connection.invoke('JoinProduct', Number(product.dataset.productId)); await updateStock(); } };
    connection.onreconnected(join);
    const start = async () => { try { await connection.start(); await join(); } catch { setTimeout(start, 5000); } };
    start();
    window.addEventListener('pagehide', () => connection.stop());
    if (order?.dataset.orderStatus === 'Created') {
        const timer = setInterval(async () => {
            try { const r = await fetch(`/Orders/Status/${order.dataset.orderId}`); if (r.ok && (await r.json()).status !== 'Created') { clearInterval(timer); location.reload(); } } catch { }
        }, 3000);
    }
})();
