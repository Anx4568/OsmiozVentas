// Mejoras opcionales: todo funciona también sin JavaScript.

// Evita que un doble clic envíe dos veces la misma venta.
document.querySelectorAll('form[data-enviar-una-vez]').forEach(form => {
    form.addEventListener('submit', evento => {
        if (form.dataset.enviado) {
            evento.preventDefault();
            return;
        }
        form.dataset.enviado = 'si';
        form.querySelector('[type=submit]').setAttribute('aria-disabled', 'true');
    });
});

// Al volver con el botón "atrás" el navegador puede restaurar la página ya enviada.
window.addEventListener('pageshow', () => {
    document.querySelectorAll('form[data-enviado]').forEach(form => {
        delete form.dataset.enviado;
        form.querySelector('[type=submit]').removeAttribute('aria-disabled');
    });
});

// Total orientativo mientras se elige la cantidad; el importe real lo calcula el servidor.
document.querySelectorAll('form[data-precio]').forEach(form => {
    const cantidad = form.querySelector('input[type=number]');
    const total = form.querySelector('[data-total]');
    const soles = new Intl.NumberFormat('es-PE', { minimumFractionDigits: 2, maximumFractionDigits: 2 });

    // Si el cupo bajó y la cantidad quedó por encima, "−" salta directo al máximo permitido.
    const siguiente = boton => Math.min(Number(cantidad.max),
        Math.max(Number(cantidad.min), (cantidad.valueAsNumber || 0) + Number(boton.dataset.paso)));

    const actualizar = () => {
        total.hidden = !(cantidad.valueAsNumber >= 1);
        total.querySelector('output').textContent = 'S/ ' + soles.format(form.dataset.precio * (cantidad.valueAsNumber || 0));
        form.querySelectorAll('[data-paso]').forEach(boton => {
            const cambio = siguiente(boton) - (cantidad.valueAsNumber || 0);
            boton.disabled = cambio * Number(boton.dataset.paso) <= 0;
        });
    };

    form.querySelectorAll('[data-paso]').forEach(boton => {
        boton.hidden = false;
        boton.addEventListener('click', () => {
            cantidad.value = siguiente(boton);
            actualizar();
        });
    });
    cantidad.addEventListener('input', actualizar);
    actualizar();
});

document.querySelectorAll('[data-imprimir]').forEach(boton => {
    boton.hidden = false;
    boton.addEventListener('click', () => window.print());
});
