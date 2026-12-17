// Genera el link de la encuesta de opinión y lo muestra para copiarlo o enviarlo por WhatsApp.
// Requiere en la vista: <input type="hidden" id="hdnURL_GenerarLinkOpinion" value='@Url.Action("GenerarLink", "Opiniones")' />
var ModuloOpinionLink = (function () {

    function telefonoWhatsApp(telefono) {
        if (!telefono) return '';
        let digitos = String(telefono).replace(/\D/g, '');
        // Celulares chilenos guardados sin código de país (9XXXXXXXX)
        if (digitos.length === 9 && digitos.startsWith('9')) digitos = '56' + digitos;
        return digitos;
    }

    function escapar(texto) {
        return $('<div>').text(texto || '').html();
    }

    function mostrar(datos, alCerrar) {
        const wa = 'https://wa.me/' + telefonoWhatsApp(datos.telefono) + '?text=' + encodeURIComponent(datos.mensaje);
        const para = datos.nombre ? ' a <strong>' + escapar(datos.nombre) + '</strong>' : '';

        Swal.fire({
            title: 'Pedir opinión',
            html:
                '<p style="font-size:14px">Envía este link' + para + '. Sirve para una sola respuesta y vence en 15 días.</p>' +
                '<input type="text" class="form-control" id="txtLinkOpinion" readonly value="' + escapar(datos.url) + '">' +
                '<div class="d-flex gap-2 justify-content-center mt-3 flex-wrap">' +
                (datos.correo
                    ? '  <button type="button" class="btn btn-primary" id="btnCorreoLinkOpinion" title="' + escapar(datos.correo) + '"><i class="fas fa-envelope me-1"></i> Enviar por correo</button>'
                    : '') +
                '  <button type="button" class="btn btn-outline-secondary" id="btnCopiarLinkOpinion"><i class="fas fa-copy me-1"></i> Copiar mensaje</button>' +
                '  <a class="btn btn-success" target="_blank" rel="noopener" href="' + wa + '"><i class="fab fa-whatsapp me-1"></i> Enviar por WhatsApp</a>' +
                '</div>',
            showConfirmButton: true,
            confirmButtonText: 'Cerrar',
            didOpen: function () {
                $('#btnCorreoLinkOpinion').on('click', function () {
                    const $btn = $(this).prop('disabled', true);
                    $.ajax({
                        url: $('#hdnURL_GenerarLinkOpinion').val().replace(/GenerarLink$/, 'EnviarCorreo'),
                        method: 'POST',
                        data: { token: datos.token },
                        success: function (r) {
                            if (r && r.success) $btn.html('<i class="fas fa-check me-1"></i> Correo enviado');
                            else { $btn.prop('disabled', false); alert((r && r.message) || 'No se pudo enviar el correo.'); }
                        },
                        error: function () { $btn.prop('disabled', false); alert('No se pudo enviar el correo.'); }
                    });
                });
                $('#btnCopiarLinkOpinion').on('click', function () {
                    const listo = function () { $('#btnCopiarLinkOpinion').html('<i class="fas fa-check me-1"></i> Copiado'); };
                    if (navigator.clipboard && window.isSecureContext) {
                        navigator.clipboard.writeText(datos.mensaje).then(listo);
                    } else {
                        const $tmp = $('<textarea>').val(datos.mensaje).appendTo('body').select();
                        document.execCommand('copy');
                        $tmp.remove();
                        listo();
                    }
                });
            }
        }).then(function () {
            if (typeof alCerrar === 'function') alCerrar();
        });
    }

    // opciones: { idPaciente, idConsulta } (ambos opcionales). alCerrar: se llama al cerrar el diálogo.
    function pedir(opciones, alCerrar) {
        opciones = opciones || {};
        $.ajax({
            url: $('#hdnURL_GenerarLinkOpinion').val(),
            method: 'POST',
            data: { idPaciente: opciones.idPaciente || null, idConsulta: opciones.idConsulta || null },
            success: function (r) {
                if (r && r.success) mostrar(r, alCerrar);
                else Swal.fire('No se pudo generar el link', (r && r.message) || '', 'error').then(function () { if (typeof alCerrar === 'function') alCerrar(); });
            },
            error: function () {
                Swal.fire('Error', 'No se pudo generar el link.', 'error').then(function () { if (typeof alCerrar === 'function') alCerrar(); });
            }
        });
    }

    return { Pedir: pedir };
})();
