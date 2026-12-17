var ModuloOpiniones = (function () {

    const textoExplicacion = { Si: 'Explicó claramente: sí', EnParte: 'Explicó claramente: en parte', No: 'Explicó claramente: no' };
    let profesionalesCargados = false;

    function escapar(texto) {
        return $('<div>').text(texto || '').html();
    }

    function estrellas(n) {
        let html = '<span class="op-estrellas">';
        for (let i = 1; i <= 5; i++) html += i <= n ? '&#9733;' : '<span class="vacia">&#9733;</span>';
        return html + '</span>';
    }

    function fecha(iso) {
        const d = new Date(iso);
        return d.toLocaleDateString('es-CL', { day: '2-digit', month: '2-digit', year: 'numeric' });
    }

    function pintar(data, mostrarProfesional) {
        $('#kpiPromedio').html(data.Promedio != null ? data.Promedio.toFixed(1) + ' <small class="op-estrellas">&#9733;</small>' : '–');
        $('#kpiTotal').text(data.Total);
        $('#kpiPendientes').text(data.EnviadasSinResponder > 0 ? data.EnviadasSinResponder + ' enviadas sin responder' : '');
        $('#kpiExplicacion').text(data.PorcentajeExplicacionClara != null ? data.PorcentajeExplicacionClara + '%' : '–');
        $('#kpiNps').text(data.Nps != null ? data.Nps : '–');
        $('#chkEncuestaAutomatica').prop('checked', !!data.EncuestaAutomatica);

        if (!profesionalesCargados && data.Profesionales && data.Profesionales.length && $('#selProfesional').length) {
            const idUsuario = parseInt($('#hdnIdUsuario').val(), 10);
            data.Profesionales.forEach(function (p) {
                if (p.Id === idUsuario) return;
                $('#selProfesional').append($('<option>').val(p.Id).text(((p.Nombres || '') + ' ' + (p.ApellidoPaterno || '')).trim()));
            });
            profesionalesCargados = true;
        }

        const $lista = $('#listaOpiniones').empty();
        if (!data.Opiniones || !data.Opiniones.length) {
            $lista.html('<p class="text-muted">Aún no hay opiniones. Comparte el link con tus pacientes o activa el envío por correo.</p>');
            return;
        }

        data.Opiniones.forEach(function (o) {
            const quien = o.Anonimo ? '<em>Anónimo</em>' : escapar(o.Paciente || 'Sin nombre');
            let chips = '';
            if (o.ExplicacionClara) chips += '<span class="op-chip">' + textoExplicacion[o.ExplicacionClara] + '</span>';
            if (o.Puntualidad != null) chips += '<span class="op-chip">Atendido a la hora: ' + (o.Puntualidad ? 'sí' : 'no') + '</span>';
            if (o.Recomendacion != null) chips += '<span class="op-chip">Recomendaría: ' + o.Recomendacion + '/10</span>';
            chips += '<span class="op-chip">Vía ' + (o.Origen === 'Correo' ? 'correo' : 'link') + '</span>';

            $lista.append(
                '<div class="op-item">' +
                '  <div class="d-flex justify-content-between flex-wrap gap-2">' +
                '    <div>' + estrellas(o.Calificacion) + ' <strong class="ms-2">' + quien + '</strong></div>' +
                '    <div class="meta">' + (mostrarProfesional ? escapar(o.Profesional) + ' · ' : '') + fecha(o.FechaRespuesta) + '</div>' +
                '  </div>' +
                '  <div>' + chips + '</div>' +
                (o.Comentario ? '  <div class="comentario">' + escapar(o.Comentario) + '</div>' : '') +
                '</div>');
        });
    }

    function cargar() {
        const profesionalId = $('#selProfesional').length ? $('#selProfesional').val() : -1;
        $.ajax({
            url: $('#hdnURL_ObtenerResumen').val(),
            data: { profesionalId: profesionalId },
            cache: false,
            success: function (r) {
                if (r && r.success) pintar(r.data, String(profesionalId) === '0');
                else Swal.fire('Error', (r && r.message) || 'No se pudieron cargar las opiniones.', 'error');
            },
            error: function () { Swal.fire('Error', 'No se pudieron cargar las opiniones.', 'error'); }
        });
    }

    function cambiarAutomatica() {
        const $chk = $('#chkEncuestaAutomatica');
        const activa = $chk.is(':checked');
        $.ajax({
            url: $('#hdnURL_CambiarEncuestaAutomatica').val(),
            method: 'POST',
            data: { activa: activa },
            success: function (r) {
                if (r && r.success) Swal.fire('', r.message, 'success');
                else { $chk.prop('checked', !activa); Swal.fire('No se pudo guardar', (r && r.message) || '', 'warning'); }
            },
            error: function () { $chk.prop('checked', !activa); Swal.fire('Error', 'No se pudo guardar el cambio.', 'error'); }
        });
    }

    $(function () {
        $('#selProfesional').on('change', cargar);
        $('#chkEncuestaAutomatica').on('change', cambiarAutomatica);
        $('#btnLinkGenerico').on('click', function () { ModuloOpinionLink.Pedir({}); });
        cargar();
    });

    return { Cargar: cargar };
})();
