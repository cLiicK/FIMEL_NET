var ModuloMiPerfil = (function () {

    // null = sin cambios; '' = quitar; Base64 = nueva
    let fotoNueva = null;

    function escapar(texto) {
        return $('<div>').text(texto == null ? '' : texto).html();
    }

    function filaPrestacion(p) {
        p = p || {};
        const sel = function (v) { return (p.Modalidad || '') === v ? ' selected' : ''; };
        const $fila = $(
            '<div class="mp-prestacion">' +
            '  <div class="row g-2 align-items-end">' +
            '    <div class="col-md-5"><label class="form-label small mb-1">Prestación</label><input class="form-control form-control-sm pr-nombre" maxlength="150" placeholder="Ej: Control ginecológico" value="' + escapar(p.Nombre) + '"></div>' +
            '    <div class="col-md-3"><label class="form-label small mb-1">Modalidad</label><select class="form-select form-select-sm pr-modalidad">' +
            '      <option value="">-</option><option value="Presencial"' + sel('Presencial') + '>Presencial</option><option value="Online"' + sel('Online') + '>Online</option><option value="Ambas"' + sel('Ambas') + '>Ambas</option></select></div>' +
            '    <div class="col-5 col-md-2"><label class="form-label small mb-1">Desde $</label><input class="form-control form-control-sm pr-desde" type="number" min="0" step="1000" value="' + (p.PrecioDesde || '') + '"></div>' +
            '    <div class="col-5 col-md-1"><label class="form-label small mb-1">Hasta $</label><input class="form-control form-control-sm pr-hasta" type="number" min="0" step="1000" value="' + (p.PrecioHasta || '') + '"></div>' +
            '    <div class="col-2 col-md-1 text-end"><button type="button" class="btn btn-sm btn-link text-danger pr-quitar" title="Quitar"><i class="fas fa-trash"></i></button></div>' +
            '    <div class="col-12"><input class="form-control form-control-sm pr-detalle" maxlength="300" placeholder="Detalle opcional (duración, qué incluye...)" value="' + escapar(p.Detalle) + '"></div>' +
            '  </div>' +
            '</div>');
        $fila.find('.pr-quitar').on('click', function () { $fila.remove(); });
        $('#listaPrestaciones').append($fila);
    }

    function leerPrestaciones() {
        return $('#listaPrestaciones .mp-prestacion').map(function () {
            const $f = $(this);
            const num = function (s) { const v = parseInt($f.find(s).val(), 10); return isNaN(v) || v <= 0 ? null : v; };
            return {
                Nombre: $f.find('.pr-nombre').val().trim(),
                Modalidad: $f.find('.pr-modalidad').val() || null,
                PrecioDesde: num('.pr-desde'),
                PrecioHasta: num('.pr-hasta'),
                Detalle: $f.find('.pr-detalle').val().trim() || null
            };
        }).get().filter(function (p) { return p.Nombre; });
    }

    // Reduce la foto a 400x400 (recorte cuadrado centrado) en JPEG
    function procesarFoto(archivo) {
        if (!archivo) return;
        if (!archivo.type.startsWith('image/')) { Swal.fire('', 'Selecciona una imagen.', 'warning'); return; }
        const lector = new FileReader();
        lector.onload = function (e) {
            const img = new Image();
            img.onload = function () {
                const lado = Math.min(img.width, img.height);
                const canvas = document.createElement('canvas');
                canvas.width = canvas.height = 400;
                canvas.getContext('2d').drawImage(img, (img.width - lado) / 2, (img.height - lado) / 2, lado, lado, 0, 0, 400, 400);
                const dataUrl = canvas.toDataURL('image/jpeg', 0.85);
                fotoNueva = dataUrl;
                $('#imgFoto').attr('src', dataUrl).removeClass('d-none');
                $('#sinFoto').addClass('d-none');
                $('#btnQuitarFoto').removeClass('d-none');
            };
            img.onerror = function () { Swal.fire('', 'No pudimos leer esa imagen.', 'warning'); };
            img.src = e.target.result;
        };
        lector.readAsDataURL(archivo);
    }

    function guardar() {
        const datos = {
            NombreMostrar: $('#NombreMostrar').val().trim(),
            Profesion: $('#Profesion').val().trim(),
            Especialidad: $('#Especialidad').val().trim(),
            Slug: $('#Slug').val().trim(),
            Descripcion: $('#Descripcion').val().trim(),
            Formacion: $('#Formacion').val().trim(),
            Temas: $('#Temas').val().trim(),
            AtiendeA: $('#AtiendeA').val().trim(),
            Presencial: $('#Presencial').is(':checked'),
            Online: $('#Online').is(':checked'),
            Region: $('#Region').val(),
            Comuna: $('#Comuna').val().trim(),
            Direccion: $('#Direccion').val().trim(),
            Telefono: $('#Telefono').val().trim(),
            EmailContacto: $('#EmailContacto').val().trim(),
            FormasPago: $('#FormasPago').val().trim(),
            Publicado: $('#Publicado').is(':checked'),
            Prestaciones: JSON.stringify(leerPrestaciones()),
            Foto: fotoNueva
        };
        if (!datos.NombreMostrar || !datos.Profesion || !datos.Slug) {
            Swal.fire('', 'Completa tu nombre, profesión y la dirección de tu perfil.', 'warning');
            return;
        }

        const $btn = $('#btnGuardarPerfil').prop('disabled', true);
        $.ajax({
            url: $('#hdnURL_GuardarPerfil').val(),
            method: 'POST',
            contentType: 'application/json',
            data: JSON.stringify(datos),
            success: function (r) {
                if (r && r.success) {
                    fotoNueva = null;
                    $('#Slug').val(r.slug);
                    $('#btnVerPerfil').attr('href', r.url).toggleClass('d-none', !datos.Publicado);
                    Swal.fire({
                        icon: 'success',
                        title: r.message,
                        html: datos.Publicado ? 'Tu perfil está en <a href="' + r.url + '" target="_blank">' + escapar(r.url) + '</a>' : 'Tu perfil está oculto.'
                    });
                } else {
                    Swal.fire('', (r && r.message) || 'No se pudo guardar el perfil.', 'warning');
                }
            },
            error: function () { Swal.fire('Error', 'No se pudo guardar el perfil.', 'error'); },
            complete: function () { $btn.prop('disabled', false); }
        });
    }

    function solicitarPlanCompleto() {
        Swal.fire({
            title: 'Cuenta completa',
            text: 'Te contactaremos para activar ficha clínica, agenda en línea y todas las funciones de Fimel. ¿Enviamos la solicitud?',
            icon: 'question',
            showCancelButton: true,
            confirmButtonText: 'Sí, quiero la cuenta completa',
            cancelButtonText: 'Ahora no'
        }).then(function (res) {
            if (!res.isConfirmed) return;
            $.post($('#hdnURL_SolicitarPlanCompleto').val())
                .done(function (r) { Swal.fire('', (r && r.message) || '', r && r.success ? 'success' : 'warning'); })
                .fail(function () { Swal.fire('Error', 'No se pudo enviar la solicitud.', 'error'); });
        });
    }

    $(function () {
        let prestaciones = [];
        try { prestaciones = JSON.parse($('#hdnPrestaciones').val() || '[]'); } catch (e) { prestaciones = []; }
        // Las guardadas vienen con propiedades PascalCase (System.Text.Json sin política)
        prestaciones.forEach(filaPrestacion);
        if (!prestaciones.length) filaPrestacion();

        $('#btnAgregarPrestacion').on('click', function () { filaPrestacion(); });
        $('#inputFoto').on('change', function () { procesarFoto(this.files[0]); this.value = ''; });
        $('#btnQuitarFoto').on('click', function () {
            fotoNueva = '';
            $('#imgFoto').addClass('d-none').attr('src', '');
            $('#sinFoto').removeClass('d-none');
            $(this).addClass('d-none');
        });
        $('#btnGuardarPerfil').on('click', guardar);
        $('#btnPlanCompleto').on('click', solicitarPlanCompleto);
        $('#btnPedirOpinionGenerica').on('click', function () { ModuloOpinionLink.Pedir({}); });
    });

    return { Guardar: guardar };
})();
