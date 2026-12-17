/*
 * Manejo global de sesión caducada (se carga en el _Layout, después de jQuery).
 * El servidor (SesionRequeridaFilter) responde 401 con { sesionExpirada: true } a cualquier llamada AJAX/fetch
 * sin sesión. Aquí se intercepta esa respuesta en todo el sitio y se muestra un modal que no se puede cerrar:
 * su único botón lleva al login y vuelve después a la página actual.
 */
var FimelSesion = (function () {
    let mostrado = false;

    function urlLogin() {
        const actual = window.location.pathname + window.location.search;
        return '/Login/Login?sesionExpirada=true&returnUrl=' + encodeURIComponent(actual);
    }

    // Overlay propio (no SweetAlert) para que ningún otro Swal.fire de la página lo reemplace o lo cierre
    function mostrarCaducada() {
        if (mostrado) return;
        mostrado = true;

        // Cierra cualquier Swal abierto (p.ej. "Guardando...") para que no quede encima ni debajo
        if (window.Swal && Swal.isVisible && Swal.isVisible()) Swal.close();

        const overlay = document.createElement('div');
        overlay.id = 'fimelSesionCaducada';
        overlay.setAttribute('role', 'alertdialog');
        overlay.setAttribute('aria-modal', 'true');
        overlay.setAttribute('aria-labelledby', 'fimelSesionCaducadaTitulo');
        overlay.style.cssText = 'position:fixed;inset:0;z-index:2147483647;background:rgba(0,0,0,.55);' +
            'display:flex;align-items:center;justify-content:center;padding:16px;';
        overlay.innerHTML =
            '<div style="background:#fff;border-radius:10px;max-width:420px;width:100%;padding:28px 24px;text-align:center;' +
            'box-shadow:0 10px 40px rgba(0,0,0,.3);font-family:inherit;">' +
            '<div style="font-size:48px;line-height:1;color:#f8bb86;margin-bottom:12px;">&#9888;</div>' +
            '<h2 id="fimelSesionCaducadaTitulo" style="font-size:1.5rem;margin:0 0 10px;color:#545454;">Sesión caducada</h2>' +
            '<p style="margin:0 0 22px;color:#545454;">Tu sesión caducó por inactividad. Vuelve a iniciar sesión para continuar.</p>' +
            '<button type="button" class="btn btn-primary" style="min-width:120px;">Aceptar</button>' +
            '</div>';

        // Bloquea Escape y cualquier interacción con la página de fondo
        document.addEventListener('keydown', function (e) {
            if (e.key === 'Escape') { e.preventDefault(); e.stopPropagation(); }
        }, true);

        overlay.querySelector('button').addEventListener('click', function () {
            // Limpiar cualquier dato de sesión en el cliente
            sessionStorage.clear();
            localStorage.clear();
            window.location.href = urlLogin();
        });

        document.body.appendChild(overlay);
        overlay.querySelector('button').focus();
    }

    function esSesionCaducada(xhr) {
        if (!xhr || xhr.status !== 401) return false;
        const data = xhr.responseJSON || (function () {
            try { return JSON.parse(xhr.responseText); } catch (e) { return null; }
        })();
        return !!(data && data.sesionExpirada);
    }

    // jQuery: si la sesión caducó, no se ejecuta el error propio de la llamada (que mostraría "Error..." genérico)
    if (window.jQuery) {
        jQuery.ajaxPrefilter(function (options) {
            const errorOriginal = options.error;
            options.error = function (xhr) {
                if (esSesionCaducada(xhr)) { mostrarCaducada(); return; }
                if (typeof errorOriginal === 'function') return errorOriginal.apply(this, arguments);
                if (Array.isArray(errorOriginal)) {
                    const args = arguments, ctx = this;
                    errorOriginal.forEach(function (fn) { if (typeof fn === 'function') fn.apply(ctx, args); });
                }
            };
        });

        // Respaldo para llamadas que manejan el error con .fail() / promesas
        jQuery(document).ajaxError(function (event, xhr) {
            if (esSesionCaducada(xhr)) mostrarCaducada();
        });
    }

    // fetch: se revisa la respuesta sin consumirla (se clona)
    if (window.fetch) {
        const fetchOriginal = window.fetch;
        window.fetch = function () {
            return fetchOriginal.apply(this, arguments).then(function (resp) {
                if (resp.status === 401) {
                    resp.clone().json().then(function (data) {
                        if (data && data.sesionExpirada) mostrarCaducada();
                    }).catch(function () { });
                }
                return resp;
            });
        };
    }

    return { mostrarCaducada: mostrarCaducada };
})();
