using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using PoliCroupier.Dominio;
using PoliCroupier.Persistencia;

namespace PoliCroupier.Controladores;

public sealed record CatalogoPoliticas(IReadOnlyList<NivelGravedad> Niveles, IReadOnlyList<ReglaPoliticaSancion> Reglas);

[Authorize(Roles = InicializacionRoles.Administrador)]
public sealed class PoliticasController(ContextoPoliCroupier contexto, RegistroAuditoria auditoria, TimeProvider reloj) : Controller
{
    private string Cuenta => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private DateTime Ahora => reloj.GetUtcNow().UtcDateTime;

    [HttpGet]
    public async Task<IActionResult> Indice(bool historico, CancellationToken token)
    {
        var niveles = await contexto.Set<NivelGravedad>().AsNoTracking().Where(n => historico || n.RetiradoEn == null)
            .OrderBy(n => n.OrdenGravedad).ThenBy(n => n.NivelGravedadId).Take(100).ToListAsync(token);
        var reglas = await contexto.Set<ReglaPoliticaSancion>().AsNoTracking().Where(r => historico || r.RetiradaEn == null)
            .OrderByDescending(r => r.ReglaPoliticaId).Take(100).ToListAsync(token);
        ViewData["Historico"] = historico;
        return View(new CatalogoPoliticas(niveles, reglas));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Nivel(int? id, string? codigo, string? nombre, byte orden, CancellationToken token)
    {
        codigo = codigo?.Trim();
        nombre = nombre?.Trim();
        if (codigo is not { Length: > 0 and <= 32 } || nombre is not { Length: > 0 and <= 100 } || orden == 0)
            return Error("Revisa el código, nombre y orden del nivel.");
        await using var transaccion = await contexto.Database.BeginTransactionAsync(token);
        var nivel = id is int existente ? await BloquearNivelAsync(existente, token) : new NivelGravedad();
        if (nivel is null || nivel.RetiradoEn != null)
            return Error("El nivel ya no está activo.");
        if (id != null && await contexto.Set<ReglaPoliticaSancion>().AnyAsync(r => r.NivelGravedadId == id, token))
            return Error("El nivel conserva su identidad porque ya fue referenciado.");
        nivel.CodigoNivel = codigo;
        nivel.NombreNivel = nombre;
        nivel.OrdenGravedad = orden;
        if (id is null)
            contexto.Add(nivel);
        try
        {
            await contexto.SaveChangesAsync(token);
            auditoria.Agregar(new EventoAuditoria { AccionCodigo = id is null ? (short)401 : (short)402,
                ActorUsuarioId = Cuenta, NivelGravedadAfectadoId = nivel.NivelGravedadId });
            await contexto.SaveChangesAsync(token);
            await transaccion.CommitAsync(token);
            return RedirectToAction(nameof(Indice));
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            return Error("El código ya fue utilizado o el orden está ocupado.");
        }
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Regla(int nivelId, byte? duracion, CancellationToken token)
    {
        if (!ModelState.IsValid || duracion is 0 or > 4)
            return Error("Selecciona una duración permitida.");
        await using var transaccion = await contexto.Database.BeginTransactionAsync(token);
        if (await BloquearNivelAsync(nivelId, token) is not { RetiradoEn: null })
            return Error("El nivel no está vigente.");

        var regla = new ReglaPoliticaSancion { NivelGravedadId = nivelId, DuracionAutorizada = duracion, VigenteDesde = Ahora };
        contexto.Add(regla);
        try
        {
            await contexto.SaveChangesAsync(token);
            auditoria.Agregar(new EventoAuditoria { AccionCodigo = 404, ActorUsuarioId = Cuenta,
                ReglaPoliticaAfectadaId = regla.ReglaPoliticaId });
            await contexto.SaveChangesAsync(token);
            await transaccion.CommitAsync(token);
            return RedirectToAction(nameof(Indice));
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            return Error("Ya existe una versión vigente para esa medida.");
        }
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Retirar(int id, bool nivel, string? justificacion, CancellationToken token)
    {
        justificacion = justificacion?.Trim();
        if (justificacion is not { Length: > 0 and <= 2000 })
            return Error("Indica el motivo del retiro.");
        await using var transaccion = await contexto.Database.BeginTransactionAsync(token);
        var consulta = contexto.Set<ReglaPoliticaSancion>();
        var nivelId = nivel ? id : await consulta.Where(r => r.ReglaPoliticaId == id)
            .Select(r => r.NivelGravedadId).SingleOrDefaultAsync(token);
        var registro = await BloquearNivelAsync(nivelId, token);
        if (registro is not { RetiradoEn: null })
            return Error("El nivel no está vigente.");
        var versiones = await consulta.Where(r => r.NivelGravedadId == nivelId && r.RetiradaEn == null
            && (nivel || r.ReglaPoliticaId == id)).OrderBy(r => r.ReglaPoliticaId).ToListAsync(token);
        if (!nivel && versiones.Count == 0)
            return Error("La versión ya no está vigente.");
        var ahora = Ahora;
        if (nivel)
        {
            registro.RetiradoEn = ahora;
            auditoria.Agregar(new EventoAuditoria { AccionCodigo = 403, ActorUsuarioId = Cuenta,
                NivelGravedadAfectadoId = nivelId, JustificacionHistorica = justificacion });
        }
        foreach (var regla in versiones)
        {
            regla.RetiradaEn = ahora < regla.VigenteDesde ? regla.VigenteDesde : ahora;
            auditoria.Agregar(new EventoAuditoria { AccionCodigo = 405, ActorUsuarioId = Cuenta,
                ReglaPoliticaAfectadaId = regla.ReglaPoliticaId, JustificacionHistorica = justificacion });
        }
        await contexto.SaveChangesAsync(token);
        await transaccion.CommitAsync(token);
        return RedirectToAction(nameof(Indice));
    }

    private Task<NivelGravedad?> BloquearNivelAsync(int id, CancellationToken token) =>
        contexto.Set<NivelGravedad>().FromSqlInterpolated(
            $"SELECT * FROM dbo.NivelGravedad WITH (UPDLOCK, HOLDLOCK) WHERE NivelGravedadId = {id}").SingleOrDefaultAsync(token);

    private IActionResult Error(string mensaje)
    {
        TempData["Error"] = mensaje;
        return RedirectToAction(nameof(Indice));
    }
}
