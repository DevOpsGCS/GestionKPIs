using GestionKPIs.Web.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GestionKPIs.Web.Controllers;

public class DatabaseController : Controller
{
    private readonly ApplicationDbContext _context;

    public DatabaseController(
        ApplicationDbContext context)
    {
        _context = context;
    }


    public async Task<IActionResult> Test()
    {
        try
        {
            var conexionOk =
                await _context.Database.CanConnectAsync();

            return Content(
                conexionOk
                    ? "CONEXION SQL SERVER EXITOSA"
                    : "NO SE PUDO CONECTAR A SQL SERVER"
            );
        }
        catch (Exception ex)
        {
            return Content(
                $"ERROR DE CONEXION: {ex.Message}"
            );
        }
    }
}