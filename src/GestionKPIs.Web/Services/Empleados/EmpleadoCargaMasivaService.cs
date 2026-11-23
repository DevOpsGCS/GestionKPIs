using System.Globalization;
using System.Net.Mail;
using ClosedXML.Excel;
using GestionKPIs.Web.Data;
using GestionKPIs.Web.Models.Evaluacion;
using GestionKPIs.Web.Models.Organizacion;
using GestionKPIs.Web.Models.ViewModels.Empleados;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace GestionKPIs.Web.Services.Empleados;

public sealed class EmpleadoCargaMasivaService
    : IEmpleadoCargaMasivaService
{
    private const long MaxFileSizeBytes =
        5 * 1024 * 1024;

    private const int MaxDataRows = 5000;

    private static readonly TimeSpan TiempoVidaCarga =
        TimeSpan.FromMinutes(30);

    private static readonly string[] EncabezadosEsperados =
    {
        "Código",
        "Nombre completo",
        "Cargo",
        "Correo electrónico",
        "Dirección organizacional",
        "Área",
        "Nivel organizacional",
        "Vigencia del nivel desde",
        "Fecha de ingreso"
    };

    private static readonly string[] FormatosFechaPermitidos =
    {
        "dd/MM/yyyy",
        "d/M/yyyy",
        "yyyy-MM-dd",
        "dd-MM-yyyy",
        "d-M-yyyy"
    };

    private readonly ApplicationDbContext _context;
    private readonly IMemoryCache _cache;

    public EmpleadoCargaMasivaService(
        ApplicationDbContext context,
        IMemoryCache cache)
    {
        _context = context;
        _cache = cache;
    }

    // =========================================================
    // FASE 1: VALIDAR Y CARGAR EN VISTA
    // NO GUARDA NADA EN LA BASE DE DATOS.
    // =========================================================

    public async Task<EmpleadoCargaMasivaResultado> ValidarAsync(
        IFormFile archivo,
        string usuarioAuditoria,
        CancellationToken cancellationToken = default)
    {
        var resultado = new EmpleadoCargaMasivaResultado
        {
            NombreArchivo = archivo.FileName
        };

        // =====================================================
        // VALIDACIONES DEL ARCHIVO
        // =====================================================

        if (archivo.Length == 0)
        {
            AgregarErrorGeneral(
                resultado,
                "Archivo",
                "El archivo seleccionado está vacío.");

            return resultado;
        }

        if (archivo.Length > MaxFileSizeBytes)
        {
            AgregarErrorGeneral(
                resultado,
                "Archivo",
                "El archivo supera el tamaño máximo permitido de 5 MB.");

            return resultado;
        }

        var extension =
            Path.GetExtension(archivo.FileName);

        if (!string.Equals(
            extension,
            ".xlsx",
            StringComparison.OrdinalIgnoreCase))
        {
            AgregarErrorGeneral(
                resultado,
                "Archivo",
                "El formato del archivo no es válido. Debe utilizar la plantilla en formato .xlsx.");

            return resultado;
        }

        // =====================================================
        // CATÁLOGOS Y CÓDIGOS EXISTENTES
        // =====================================================

        var direcciones =
            await _context.Direcciones
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Select(x => new
                {
                    x.DireccionId,
                    x.Nombre,
                    x.Activo
                })
                .ToListAsync(cancellationToken);

        var areas =
            await _context.Areas
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Select(x => new
                {
                    x.AreaId,
                    x.DireccionId,
                    x.Nombre,
                    x.Activo
                })
                .ToListAsync(cancellationToken);

        var niveles =
            await _context.NivelesOrganizacionales
                .AsNoTracking()
                .Select(x => new
                {
                    x.NivelOrganizacionalId,
                    x.Codigo,
                    x.Nombre,
                    x.Activo
                })
                .ToListAsync(cancellationToken);

        var codigosBase =
            new HashSet<string>(
                (await _context.Empleados
                    .IgnoreQueryFilters()
                    .AsNoTracking()
                    .Select(x => x.Codigo)
                    .ToListAsync(cancellationToken))
                    .Select(NormalizarClave),
                StringComparer.OrdinalIgnoreCase);

        var filas =
            new List<FilaEmpleadoImportacion>();

        // =====================================================
        // ABRIR Y VALIDAR EXCEL
        // =====================================================

        try
        {
            using var stream =
                archivo.OpenReadStream();

            using var workbook =
                new XLWorkbook(stream);

            var worksheet =
                workbook.Worksheets.FirstOrDefault();

            if (worksheet is null)
            {
                AgregarErrorGeneral(
                    resultado,
                    "Archivo",
                    "El archivo Excel no contiene una hoja de trabajo.");

                return resultado;
            }

            var rangoUsado =
                worksheet.RangeUsed(
                    XLCellsUsedOptions.Contents);

            if (rangoUsado is null)
            {
                AgregarErrorGeneral(
                    resultado,
                    "Estructura",
                    "El archivo Excel no contiene información.");

                return resultado;
            }

            var ultimaColumnaConContenido =
                rangoUsado.RangeAddress
                    .LastAddress.ColumnNumber;

            if (ultimaColumnaConContenido !=
                EncabezadosEsperados.Length)
            {
                AgregarErrorGeneral(
                    resultado,
                    "Estructura",
                    $"La plantilla debe contener exactamente {EncabezadosEsperados.Length} columnas. Se detectaron {ultimaColumnaConContenido} columnas con contenido.");
            }

            for (var columna = 1;
                 columna <= EncabezadosEsperados.Length;
                 columna++)
            {
                var actual =
                    worksheet.Cell(1, columna)
                        .GetString()
                        .Trim();

                var esperado =
                    EncabezadosEsperados[columna - 1];

                if (!string.Equals(
                    actual,
                    esperado,
                    StringComparison.Ordinal))
                {
                    AgregarErrorGeneral(
                        resultado,
                        $"Columna {columna}",
                        $"Encabezado inválido. Se esperaba \"{esperado}\" y se encontró \"{actual}\".");
                }
            }

            // Si la estructura está mal, no intentamos interpretar filas.
            if (resultado.ErroresGenerales.Count > 0)
                return resultado;

            var ultimaFila =
                rangoUsado.RangeAddress
                    .LastAddress.RowNumber;

            if (ultimaFila < 2)
            {
                AgregarErrorGeneral(
                    resultado,
                    "Archivo",
                    "La plantilla no contiene empleados para procesar.");

                return resultado;
            }

            if (ultimaFila - 1 > MaxDataRows)
            {
                AgregarErrorGeneral(
                    resultado,
                    "Archivo",
                    $"La carga permite un máximo de {MaxDataRows:N0} filas por archivo.");

                return resultado;
            }

            for (var numeroFila = 2;
                 numeroFila <= ultimaFila;
                 numeroFila++)
            {
                var filaExcel =
                    worksheet.Row(numeroFila);

                if (FilaEstaVacia(filaExcel))
                    continue;

                var fila =
                    new FilaEmpleadoImportacion
                    {
                        NumeroFila = numeroFila,
                        Codigo = LeerTexto(
                            worksheet.Cell(numeroFila, 1)),
                        NombreCompleto = LeerTexto(
                            worksheet.Cell(numeroFila, 2)),
                        Cargo = LeerTexto(
                            worksheet.Cell(numeroFila, 3)),
                        Correo = LeerTexto(
                            worksheet.Cell(numeroFila, 4)),
                        DireccionTexto = LeerTexto(
                            worksheet.Cell(numeroFila, 5)),
                        AreaTexto = LeerTexto(
                            worksheet.Cell(numeroFila, 6)),
                        NivelTexto = LeerTexto(
                            worksheet.Cell(numeroFila, 7))
                    };

                resultado.FilasProcesadas++;

                // =============================================
                // CAMPOS OBLIGATORIOS
                // Únicamente Correo electrónico puede ir vacío.
                // =============================================

                ValidarObligatorio(
                    fila,
                    fila.Codigo,
                    "Código");

                ValidarObligatorio(
                    fila,
                    fila.NombreCompleto,
                    "Nombre completo");

                ValidarObligatorio(
                    fila,
                    fila.Cargo,
                    "Cargo");

                ValidarObligatorio(
                    fila,
                    fila.DireccionTexto,
                    "Dirección organizacional");

                ValidarObligatorio(
                    fila,
                    fila.AreaTexto,
                    "Área");

                ValidarObligatorio(
                    fila,
                    fila.NivelTexto,
                    "Nivel organizacional");

                // =============================================
                // LONGITUDES Y CORREO
                // =============================================

                if (fila.Codigo.Length > 30)
                {
                    AgregarErrorFila(
                        fila,
                        "Código",
                        "El código no puede exceder 30 caracteres.");
                }

                if (fila.NombreCompleto.Length > 200)
                {
                    AgregarErrorFila(
                        fila,
                        "Nombre completo",
                        "El nombre completo no puede exceder 200 caracteres.");
                }

                if (fila.Cargo.Length > 150)
                {
                    AgregarErrorFila(
                        fila,
                        "Cargo",
                        "El cargo no puede exceder 150 caracteres.");
                }

                if (fila.Correo.Length > 200)
                {
                    AgregarErrorFila(
                        fila,
                        "Correo electrónico",
                        "El correo electrónico no puede exceder 200 caracteres.");
                }
                else if (!string.IsNullOrWhiteSpace(
                    fila.Correo) &&
                    !CorreoEsValido(fila.Correo))
                {
                    AgregarErrorFila(
                        fila,
                        "Correo electrónico",
                        "El correo electrónico no tiene un formato válido.");
                }

                // =============================================
                // FECHAS
                // =============================================

                var celdaVigencia =
                    worksheet.Cell(numeroFila, 8);

                var celdaIngreso =
                    worksheet.Cell(numeroFila, 9);

                if (CeldaEstaVacia(celdaVigencia))
                {
                    AgregarErrorFila(
                        fila,
                        "Vigencia del nivel desde",
                        "La vigencia del nivel es obligatoria.");
                }
                else if (TryLeerFecha(
                    celdaVigencia,
                    out var vigencia))
                {
                    fila.VigenciaDesde = vigencia;
                }
                else
                {
                    AgregarErrorFila(
                        fila,
                        "Vigencia del nivel desde",
                        "La fecha no tiene un formato válido. Utilice una fecha de Excel o el formato dd/MM/yyyy.");
                }

                if (CeldaEstaVacia(celdaIngreso))
                {
                    AgregarErrorFila(
                        fila,
                        "Fecha de ingreso",
                        "La fecha de ingreso es obligatoria.");
                }
                else if (TryLeerFecha(
                    celdaIngreso,
                    out var fechaIngreso))
                {
                    fila.FechaIngreso = fechaIngreso;
                }
                else
                {
                    AgregarErrorFila(
                        fila,
                        "Fecha de ingreso",
                        "La fecha no tiene un formato válido. Utilice una fecha de Excel o el formato dd/MM/yyyy.");
                }

                if (fila.VigenciaDesde.HasValue &&
                    fila.FechaIngreso.HasValue &&
                    fila.VigenciaDesde.Value <
                    fila.FechaIngreso.Value)
                {
                    AgregarErrorFila(
                        fila,
                        "Vigencia del nivel desde",
                        "La vigencia del nivel no puede ser anterior a la fecha de ingreso. Puede ser igual o posterior.");
                }

                // =============================================
                // DUPLICIDAD CONTRA BASE
                // =============================================

                if (!string.IsNullOrWhiteSpace(
                    fila.Codigo) &&
                    codigosBase.Contains(
                        NormalizarClave(fila.Codigo)))
                {
                    AgregarErrorFila(
                        fila,
                        "Código",
                        "El código ya existe en la base de datos.");
                }

                // =============================================
                // DIRECCIÓN
                // =============================================

                if (!string.IsNullOrWhiteSpace(
                    fila.DireccionTexto))
                {
                    var direccion =
                        direcciones.FirstOrDefault(x =>
                            NormalizarClave(x.Nombre) ==
                            NormalizarClave(
                                fila.DireccionTexto));

                    if (direccion is null)
                    {
                        AgregarErrorFila(
                            fila,
                            "Dirección organizacional",
                            $"La dirección \"{fila.DireccionTexto}\" no existe.");
                    }
                    else if (!direccion.Activo)
                    {
                        AgregarErrorFila(
                            fila,
                            "Dirección organizacional",
                            $"La dirección \"{fila.DireccionTexto}\" se encuentra inactiva.");
                    }
                    else
                    {
                        fila.DireccionId =
                            direccion.DireccionId;
                    }
                }

                // =============================================
                // ÁREA
                // =============================================

                if (!string.IsNullOrWhiteSpace(
                    fila.AreaTexto))
                {
                    var areasMismoNombre =
                        areas.Where(x =>
                            NormalizarClave(x.Nombre) ==
                            NormalizarClave(fila.AreaTexto))
                        .ToList();

                    var area =
                        fila.DireccionId.HasValue
                            ? areasMismoNombre
                                .FirstOrDefault(x =>
                                    x.DireccionId ==
                                    fila.DireccionId.Value)
                            : null;

                    if (area is null)
                    {
                        if (areasMismoNombre.Count > 0)
                        {
                            AgregarErrorFila(
                                fila,
                                "Área",
                                $"El área \"{fila.AreaTexto}\" existe, pero no pertenece a la dirección indicada.");
                        }
                        else
                        {
                            AgregarErrorFila(
                                fila,
                                "Área",
                                $"El área \"{fila.AreaTexto}\" no existe.");
                        }
                    }
                    else if (!area.Activo)
                    {
                        AgregarErrorFila(
                            fila,
                            "Área",
                            $"El área \"{fila.AreaTexto}\" se encuentra inactiva.");
                    }
                    else
                    {
                        fila.AreaId = area.AreaId;
                    }
                }

                // =============================================
                // NIVEL ORGANIZACIONAL
                // =============================================

                if (!string.IsNullOrWhiteSpace(
                    fila.NivelTexto))
                {
                    var nivel =
                        niveles.FirstOrDefault(x =>
                            NormalizarClave(x.Codigo) ==
                                NormalizarClave(fila.NivelTexto) ||
                            NormalizarClave(x.Nombre) ==
                                NormalizarClave(fila.NivelTexto));

                    if (nivel is null)
                    {
                        AgregarErrorFila(
                            fila,
                            "Nivel organizacional",
                            $"El nivel organizacional \"{fila.NivelTexto}\" no existe.");
                    }
                    else if (!nivel.Activo)
                    {
                        AgregarErrorFila(
                            fila,
                            "Nivel organizacional",
                            $"El nivel organizacional \"{fila.NivelTexto}\" se encuentra inactivo.");
                    }
                    else
                    {
                        fila.NivelOrganizacionalId =
                            nivel.NivelOrganizacionalId;

                        fila.NivelTexto =
                            $"{nivel.Codigo} - {nivel.Nombre}";
                    }
                }

                filas.Add(fila);
            }
        }
        catch (Exception)
        {
            AgregarErrorGeneral(
                resultado,
                "Archivo",
                "No fue posible leer el archivo. Verifique que sea un archivo Excel .xlsx válido y que no esté dañado.");

            return resultado;
        }

        if (filas.Count == 0)
        {
            AgregarErrorGeneral(
                resultado,
                "Archivo",
                "La plantilla no contiene empleados para procesar.");

            return resultado;
        }

        // =====================================================
        // DUPLICIDAD DENTRO DEL MISMO ARCHIVO
        // =====================================================

        var gruposDuplicados =
            filas
                .Where(x =>
                    !string.IsNullOrWhiteSpace(
                        x.Codigo))
                .GroupBy(
                    x => NormalizarClave(x.Codigo),
                    StringComparer.OrdinalIgnoreCase)
                .Where(x => x.Count() > 1)
                .ToList();

        foreach (var grupo in gruposDuplicados)
        {
            var filasDuplicadas =
                string.Join(
                    ", ",
                    grupo.Select(x =>
                        x.NumeroFila));

            foreach (var fila in grupo)
            {
                AgregarErrorFila(
                    fila,
                    "Código",
                    $"El código está duplicado dentro del archivo. Aparece en las filas {filasDuplicadas}.");
            }
        }

        resultado.Filas =
            filas
                .OrderBy(x => x.NumeroFila)
                .Select(ConvertirFilaViewModel)
                .ToList();

        resultado.RegistrosValidos =
            filas.Count(x => x.Errores.Count == 0);

        resultado.RegistrosInvalidos =
            filas.Count(x => x.Errores.Count > 0);

        // =====================================================
        // GUARDAR TEMPORALMENTE LA VALIDACIÓN
        // =====================================================

        if (resultado.RegistrosValidos > 0)
        {
            var token =
                Guid.NewGuid().ToString("N");

            var carga =
                new CargaTemporal
                {
                    UsuarioAuditoria =
                        usuarioAuditoria,
                    NombreArchivo =
                        archivo.FileName,
                    Filas = filas
                };

            _cache.Set(
                ObtenerClaveCache(token),
                carga,
                new MemoryCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow =
                        TiempoVidaCarga
                });

            resultado.TokenCarga = token;
        }

        return resultado;
    }

    // =========================================================
    // FASE 2: GUARDAR LOS REGISTROS VÁLIDOS
    // =========================================================

    public async Task<EmpleadoCargaMasivaGuardarResultado> GuardarAsync(
        string tokenCarga,
        string usuarioAuditoria,
        CancellationToken cancellationToken = default)
    {
        var resultado =
            new EmpleadoCargaMasivaGuardarResultado();

        if (string.IsNullOrWhiteSpace(tokenCarga) ||
            !_cache.TryGetValue(
                ObtenerClaveCache(tokenCarga),
                out CargaTemporal? carga) ||
            carga is null ||
            !string.Equals(
                carga.UsuarioAuditoria,
                usuarioAuditoria,
                StringComparison.OrdinalIgnoreCase))
        {
            resultado.TokenValido = false;
            resultado.Mensaje =
                "La validación ya no está disponible o expiró. Vuelva a seleccionar y validar el archivo.";

            return resultado;
        }

        resultado.TokenValido = true;
        resultado.TotalArchivo =
            carga.Filas.Count;

        var filasValidas =
            carga.Filas
                .Where(x => x.Errores.Count == 0)
                .OrderBy(x => x.NumeroFila)
                .ToList();

        resultado.RegistrosSolicitados =
            filasValidas.Count;

        // Los registros originalmente inválidos nunca se procesan.
        resultado.RegistrosOmitidos =
            carga.Filas.Count - filasValidas.Count;

        foreach (var fila in filasValidas)
        {
            cancellationToken
                .ThrowIfCancellationRequested();

            var erroresActuales =
                await RevalidarAntesDeGuardarAsync(
                    fila,
                    cancellationToken);

            if (erroresActuales.Count > 0)
            {
                resultado.RegistrosOmitidos++;

                resultado.Errores.Add(
                    $"Fila {fila.NumeroFila} ({fila.Codigo}): {string.Join(" ", erroresActuales)}");

                continue;
            }

            await using var transaction =
                await _context.Database
                    .BeginTransactionAsync(
                        cancellationToken);

            try
            {
                var empleado =
                    new Empleado
                    {
                        Codigo =
                            fila.Codigo
                                .Trim()
                                .ToUpperInvariant(),
                        NombreCompleto =
                            fila.NombreCompleto.Trim(),
                        Cargo =
                            fila.Cargo.Trim(),
                        Correo =
                            string.IsNullOrWhiteSpace(
                                fila.Correo)
                                ? null
                                : fila.Correo
                                    .Trim()
                                    .ToLowerInvariant(),
                        DireccionId =
                            fila.DireccionId!.Value,
                        AreaId =
                            fila.AreaId!.Value,
                        FechaIngreso =
                            fila.FechaIngreso!.Value,
                        Activo = true,
                        FechaCreacion =
                            DateTimeOffset.UtcNow,
                        UsuarioCreacion =
                            usuarioAuditoria
                    };

                _context.Empleados.Add(empleado);

                await _context.SaveChangesAsync(
                    cancellationToken);

                var nivelEmpleado =
                    new EmpleadoNivel
                    {
                        EmpleadoId =
                            empleado.EmpleadoId,
                        NivelOrganizacionalId =
                            fila.NivelOrganizacionalId!
                                .Value,
                        VigenciaDesde =
                            fila.VigenciaDesde!
                                .Value,
                        VigenciaHasta = null,
                        Activo = true,
                        FechaCreacion =
                            DateTimeOffset.UtcNow,
                        UsuarioCreacion =
                            usuarioAuditoria
                    };

                _context.EmpleadosNiveles.Add(
                    nivelEmpleado);

                await _context.SaveChangesAsync(
                    cancellationToken);

                await transaction.CommitAsync(
                    cancellationToken);

                resultado.RegistrosInsertados++;
            }
            catch (DbUpdateException)
            {
                await transaction.RollbackAsync(
                    cancellationToken);

                resultado.RegistrosOmitidos++;

                resultado.Errores.Add(
                    $"Fila {fila.NumeroFila} ({fila.Codigo}): no pudo guardarse porque los datos cambiaron o se produjo una restricción de base de datos.");
            }
            finally
            {
                // Evita dejar entidades fallidas en el ChangeTracker
                // y permite continuar con el resto del archivo.
                _context.ChangeTracker.Clear();
            }
        }

        _cache.Remove(
            ObtenerClaveCache(tokenCarga));

        if (resultado.RegistrosInsertados == 0)
        {
            resultado.Mensaje =
                "No fue posible guardar ningún empleado.";
        }
        else if (resultado.RegistrosOmitidos > 0)
        {
            resultado.Mensaje =
                $"Se guardaron {resultado.RegistrosInsertados} empleado(s) y {resultado.RegistrosOmitidos} registro(s) no fueron procesados.";
        }
        else
        {
            resultado.Mensaje =
                $"Se guardaron {resultado.RegistrosInsertados} empleado(s) correctamente.";
        }

        return resultado;
    }

    // =========================================================
    // REVALIDAR JUSTO ANTES DE INSERTAR
    // Protege frente a cambios entre Validar y Guardar.
    // =========================================================

    private async Task<List<string>> RevalidarAntesDeGuardarAsync(
        FilaEmpleadoImportacion fila,
        CancellationToken cancellationToken)
    {
        var errores =
            new List<string>();

        var codigo =
            fila.Codigo
                .Trim()
                .ToUpperInvariant();

        if (await _context.Empleados
            .IgnoreQueryFilters()
            .AsNoTracking()
            .AnyAsync(
                x => x.Codigo.ToUpper() == codigo,
                cancellationToken))
        {
            errores.Add(
                "El código ya existe en la base de datos.");
        }

        var direccionActiva =
            fila.DireccionId.HasValue &&
            await _context.Direcciones
                .IgnoreQueryFilters()
                .AsNoTracking()
                .AnyAsync(
                    x =>
                        x.DireccionId ==
                            fila.DireccionId.Value &&
                        x.Activo,
                    cancellationToken);

        if (!direccionActiva)
        {
            errores.Add(
                "La dirección ya no existe o se encuentra inactiva.");
        }

        var areaActiva =
            fila.AreaId.HasValue &&
            fila.DireccionId.HasValue &&
            await _context.Areas
                .IgnoreQueryFilters()
                .AsNoTracking()
                .AnyAsync(
                    x =>
                        x.AreaId == fila.AreaId.Value &&
                        x.DireccionId ==
                            fila.DireccionId.Value &&
                        x.Activo,
                    cancellationToken);

        if (!areaActiva)
        {
            errores.Add(
                "El área ya no existe, está inactiva o no pertenece a la dirección indicada.");
        }

        var nivelActivo =
            fila.NivelOrganizacionalId.HasValue &&
            await _context.NivelesOrganizacionales
                .AsNoTracking()
                .AnyAsync(
                    x =>
                        x.NivelOrganizacionalId ==
                            fila.NivelOrganizacionalId.Value &&
                        x.Activo,
                    cancellationToken);

        if (!nivelActivo)
        {
            errores.Add(
                "El nivel organizacional ya no existe o se encuentra inactivo.");
        }

        return errores;
    }

    private static EmpleadoCargaMasivaFilaViewModel ConvertirFilaViewModel(
        FilaEmpleadoImportacion fila)
    {
        return new EmpleadoCargaMasivaFilaViewModel
        {
            Fila = fila.NumeroFila,
            Codigo = fila.Codigo,
            NombreCompleto = fila.NombreCompleto,
            Cargo = fila.Cargo,
            Correo = fila.Correo,
            Direccion = fila.DireccionTexto,
            Area = fila.AreaTexto,
            NivelOrganizacional = fila.NivelTexto,
            VigenciaDesde = fila.VigenciaDesde,
            FechaIngreso = fila.FechaIngreso,
            EsValida = fila.Errores.Count == 0,
            Errores = fila.Errores
                .Select(x =>
                    $"{x.Campo}: {x.Mensaje}")
                .ToList()
        };
    }

    private static bool FilaEstaVacia(
        IXLRow fila)
    {
        for (var columna = 1;
             columna <= EncabezadosEsperados.Length;
             columna++)
        {
            if (!string.IsNullOrWhiteSpace(
                fila.Cell(columna)
                    .GetFormattedString()))
            {
                return false;
            }
        }

        return true;
    }

    private static bool CeldaEstaVacia(
        IXLCell celda)
    {
        return string.IsNullOrWhiteSpace(
            celda.GetFormattedString());
    }

    private static string LeerTexto(
        IXLCell celda)
    {
        return celda.GetFormattedString().Trim();
    }

    private static bool TryLeerFecha(
        IXLCell celda,
        out DateOnly fecha)
    {
        fecha = default;

        if (celda.TryGetValue<DateTime>(
            out var fechaExcel))
        {
            fecha =
                DateOnly.FromDateTime(
                    fechaExcel);

            return true;
        }

        if (celda.DataType ==
            XLDataType.Number)
        {
            try
            {
                var numero =
                    celda.GetDouble();

                var fechaSerial =
                    DateTime.FromOADate(
                        numero);

                fecha =
                    DateOnly.FromDateTime(
                        fechaSerial);

                return true;
            }
            catch
            {
                // Se intenta como texto abajo.
            }
        }

        var texto =
            celda.GetFormattedString()
                .Trim();

        return DateOnly.TryParseExact(
            texto,
            FormatosFechaPermitidos,
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out fecha);
    }

    private static bool CorreoEsValido(
        string correo)
    {
        try
        {
            var address =
                new MailAddress(correo);

            return string.Equals(
                address.Address,
                correo,
                StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }

    private static string NormalizarClave(
        string? valor)
    {
        return (valor ?? string.Empty)
            .Trim()
            .ToUpperInvariant();
    }

    private static void ValidarObligatorio(
        FilaEmpleadoImportacion fila,
        string? valor,
        string campo)
    {
        if (string.IsNullOrWhiteSpace(valor))
        {
            AgregarErrorFila(
                fila,
                campo,
                $"El campo {campo} es obligatorio.");
        }
    }

    private static void AgregarErrorFila(
        FilaEmpleadoImportacion fila,
        string campo,
        string mensaje)
    {
        fila.Errores.Add(
            new ErrorFila
            {
                Campo = campo,
                Mensaje = mensaje
            });
    }

    private static void AgregarErrorGeneral(
        EmpleadoCargaMasivaResultado resultado,
        string campo,
        string mensaje)
    {
        resultado.ErroresGenerales.Add(
            new EmpleadoCargaMasivaErrorViewModel
            {
                Fila = 0,
                Codigo = null,
                Campo = campo,
                Mensaje = mensaje
            });
    }

    private static string ObtenerClaveCache(
        string token)
    {
        return $"EMPLEADOS_CARGA_MASIVA:{token}";
    }

    private sealed class CargaTemporal
    {
        public string UsuarioAuditoria { get; set; }
            = string.Empty;

        public string NombreArchivo { get; set; }
            = string.Empty;

        public List<FilaEmpleadoImportacion> Filas { get; set; }
            = new();
    }

    private sealed class FilaEmpleadoImportacion
    {
        public int NumeroFila { get; set; }

        public string Codigo { get; set; }
            = string.Empty;

        public string NombreCompleto { get; set; }
            = string.Empty;

        public string Cargo { get; set; }
            = string.Empty;

        public string Correo { get; set; }
            = string.Empty;

        public string DireccionTexto { get; set; }
            = string.Empty;

        public string AreaTexto { get; set; }
            = string.Empty;

        public string NivelTexto { get; set; }
            = string.Empty;

        public int? DireccionId { get; set; }

        public int? AreaId { get; set; }

        public int? NivelOrganizacionalId { get; set; }

        public DateOnly? VigenciaDesde { get; set; }

        public DateOnly? FechaIngreso { get; set; }

        public List<ErrorFila> Errores { get; set; }
            = new();
    }

    private sealed class ErrorFila
    {
        public string Campo { get; set; }
            = string.Empty;

        public string Mensaje { get; set; }
            = string.Empty;
    }
}
