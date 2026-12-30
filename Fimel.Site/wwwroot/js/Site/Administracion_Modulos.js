var ModuloAdminModulos = (function () {

    var _modulos = [];
    var _perfiles = [];
    var _pares = [];

    function buscarPar(idModulo, idPerfil) {
        return _pares.find(function (p) { return p.ModuloId == idModulo && p.PerfilId == idPerfil; });
    }

    function esc(s) {
        return $('<div>').text(s == null ? '' : String(s)).html();
    }

    // Un grupo es un módulo sin Controller: agrupa en el menú a los módulos cuyo IdPadre apunta a él
    function esGrupo(m) { return !m.Controller; }

    function filaModulo(m, grupos) {
        var opciones = '<option value="0">Sin grupo</option>';
        grupos.forEach(function (g) {
            opciones += '<option value="' + g.Id + '"' + (m.IdPadre == g.Id ? ' selected' : '') + '>' + esc(g.Nombre) + '</option>';
        });
        var html = '<tr><td class="ps-4">' + esc(m.Nombre) + ' <span class="text-muted small">(' + esc(m.Controller) + '/' + esc(m.Accion) + ')</span></td>' +
            '<td><select class="form-select form-select-sm" aria-label="Grupo de ' + esc(m.Nombre) + '" onchange="ModuloAdminModulos.CambiarGrupo(' + m.Id + ', this.value)">' + opciones + '</select></td>';
        _perfiles.forEach(function (p) {
            var par = buscarPar(m.Id, p.Id);
            var checked = par ? 'checked' : '';
            html += '<td class="text-center">' +
                '<input type="checkbox" class="form-check-input" aria-label="' + esc(m.Nombre) + ' para ' + esc(p.Descripcion) + '" ' + checked +
                ' onchange="ModuloAdminModulos.Toggle(' + m.Id + ',' + p.Id + ', this.checked)">' +
                '</td>';
        });
        return html + '</tr>';
    }

    function render() {
        var htmlHead = '<th>Módulo</th><th style="min-width: 170px">Grupo del menú</th>';
        _perfiles.forEach(function (p) {
            htmlHead += '<th class="text-center">' + esc(p.Descripcion) + '</th>';
        });
        $('#trEncabezadoPerfiles').html(htmlHead);

        var porOrden = function (a, b) { return a.Orden - b.Orden; };
        var grupos = _modulos.filter(esGrupo).sort(porOrden);
        var modulos = _modulos.filter(function (m) { return !esGrupo(m); }).sort(porOrden);
        var columnas = 2 + _perfiles.length;
        var htmlBody = '';

        grupos.forEach(function (g) {
            htmlBody += '<tr class="table-light"><td colspan="' + columnas + '"><strong>' + esc(g.Nombre) + '</strong> ' +
                '<span class="badge bg-secondary">Grupo · orden ' + g.Orden + '</span></td></tr>';
            modulos.filter(function (m) { return m.IdPadre == g.Id; }).forEach(function (m) {
                htmlBody += filaModulo(m, grupos);
            });
        });

        var sueltos = modulos.filter(function (m) { return !grupos.some(function (g) { return g.Id == m.IdPadre; }); });
        if (sueltos.length) {
            htmlBody += '<tr class="table-light"><td colspan="' + columnas + '"><strong>Sin grupo</strong> ' +
                '<span class="text-muted small">(van directo en el menú)</span></td></tr>';
            sueltos.forEach(function (m) { htmlBody += filaModulo(m, grupos); });
        }

        $('#tbodyMatriz').html(htmlBody || '<tr><td class="text-center text-muted">Sin módulos</td></tr>');
    }

    return {

        IniciarScripts: function () {
            $.ajax({
                url: $('#hdnURL_ObtenerMatriz').val(), method: 'GET',
                success: function (r) {
                    if (r.success) {
                        _modulos = r.modulos;
                        _perfiles = r.perfiles;
                        _pares = r.pares;
                        render();
                    }
                }
            });
        },

        CambiarGrupo: function (idModulo, idPadre) {
            $.post($('#hdnURL_AsignarGrupoModulo').val(), { idModulo: idModulo, idPadre: idPadre }, function (r) {
                if (!r.success) Swal.fire('Módulos', r.message || 'No se pudo cambiar el grupo.', 'error');
                ModuloAdminModulos.IniciarScripts();
            });
        },

        NuevoGrupo: function () {
            Swal.fire({
                title: 'Nuevo grupo del menú',
                html: '<input id="swalNombreGrupo" class="swal2-input" placeholder="Nombre, p. ej. Pacientes" aria-label="Nombre del grupo">' +
                    '<input id="swalOrdenGrupo" type="number" class="swal2-input" placeholder="Orden en el menú" aria-label="Orden en el menú" value="60">',
                showCancelButton: true,
                confirmButtonText: 'Crear',
                cancelButtonText: 'Cancelar',
                preConfirm: function () {
                    var nombre = $('#swalNombreGrupo').val().trim();
                    if (!nombre) { Swal.showValidationMessage('Escribe el nombre del grupo'); return false; }
                    return { nombre: nombre, orden: parseInt($('#swalOrdenGrupo').val(), 10) || 0 };
                }
            }).then(function (res) {
                if (!res.isConfirmed) return;
                $.post($('#hdnURL_CrearGrupoModulo').val(), res.value, function (r) {
                    if (!r.success) Swal.fire('Módulos', r.message || 'Error al crear el grupo.', 'error');
                    ModuloAdminModulos.IniciarScripts();
                });
            });
        },

        Toggle: function (idModulo, idPerfil, marcado) {
            if (marcado) {
                $.post($('#hdnURL_AsignarModuloPerfil').val(), { idModulo: idModulo, idPerfil: idPerfil }, function (r) {
                    if (r.success) ModuloAdminModulos.IniciarScripts();
                });
            } else {
                var par = buscarPar(idModulo, idPerfil);
                if (!par) return;
                $.post($('#hdnURL_QuitarModuloPerfil').val(), { id: par.Id }, function (r) {
                    if (r.success) ModuloAdminModulos.IniciarScripts();
                });
            }
        }
    };
})();

$(function () { ModuloAdminModulos.IniciarScripts(); });
