using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PoliCroupier.Dominio;
using PoliCroupier.Servicios;

namespace PoliCroupier.Persistencia;

internal sealed class DemostracionMercado(ContextoPoliCroupier db, ComercioSimulado comercio,
    UserManager<Usuario> usuarios, RegistroAuditoria auditoria)
{
    public async Task PrepararAsync(CancellationToken token = default)
    {
        await using var tx = await db.Database.BeginTransactionAsync(token);
        await comercio.CoordinarAsync(token);
        await CategoriaAsync("Automóviles", token);
        await CategoriaAsync("Relojes", token);
        await CategoriaAsync("Figuras coleccionables", token);
        if (await db.Set<OperacionSimulada>().AnyAsync(o => o.IdentificadorOperacion == "DEMO-MERCADO-COMPRA", token))
        {
            await tx.CommitAsync(token);
            return;
        }

        var vendedor = await CrearCuentaAsync("tienda", "Estudio Cancha", InicializacionRoles.Vendedor);
        var vendedorDos = await CrearCuentaAsync("deporte", "Distrito Deportivo", InicializacionRoles.Vendedor);
        var comprador = await CrearCuentaAsync("comprador", "Comprador de demostración", InicializacionRoles.Comprador);
        var tecnologia = await CategoriaAsync("Tecnología", token);
        var deporte = await CategoriaAsync("Deportes", token);
        var ropa = await CategoriaAsync("Ropa y calzado", token);
        var ahora = comercio.Ahora;
        var compra = await ArticuloAsync(vendedor, tecnologia, 1, "Control inalámbrico Arena",
            "Control para juegos deportivos con dos mandos analógicos y acabado mate.", "demo-control", 850, token);
        await ArticuloAsync(vendedorDos, ropa, 1, "Tenis Sprint blancos",
            "Calzado ligero para uso recreativo, talla ficticia 27.", "demo-tenis", 920, token);
        var vendida = await ArticuloAsync(vendedorDos, deporte, 1, "Camiseta del torneo local",
            "Camiseta de colección de un equipo ficticio.", "demo-camiseta", 360, token);
        var abierta = await ArticuloAsync(vendedor, tecnologia, 2, "Control Arena edición de torneo",
            "Edición de demostración con caja para colección.", "demo-control", null, token);
        var abiertaDos = await ArticuloAsync(vendedorDos, ropa, 2, "Tenis de colección Sprint",
            "Par de demostración para la subasta de la comunidad.", "demo-tenis", null, token);
        var cerrada = await ArticuloAsync(vendedorDos, deporte, 2, "Camiseta edición final",
            "Artículo de demostración con adjudicación registrada.", "demo-camiseta", null, token);

        var operacionCompra = await comercio.CrearOperacionAsync(1, 2, "Compra de demostración", token,
            (comprador.Id, 1), (vendedorDos.Id, 2));
        operacionCompra.IdentificadorOperacion = "DEMO-MERCADO-COMPRA";
        db.Add(new CompraSimulada { ArticuloId = vendida.ArticuloId, OperacionId = operacionCompra.OperacionId, ImporteAcordado = 360 });
        db.Add(Cumplido(operacionCompra.OperacionId, comprador.Id, vendedorDos.Id, 360, ahora.AddDays(-6), false));
        auditoria.Agregar(new EventoAuditoria { AccionCodigo = 204, ActorUsuarioId = comprador.Id,
            OperacionAfectadaId = operacionCompra.OperacionId });

        foreach (var actual in new[] { abierta, abiertaDos })
            db.Add(new SubastaSimulada { ArticuloId = actual.ArticuloId, AbreEn = ahora.AddHours(-2),
                CierraEn = ahora.AddDays(actual == abierta ? 4 : 9), Estado = 1, PrecioInicial = 400, IncrementoMinimo = 25 });

        var operacionSubasta = await comercio.CrearOperacionAsync(2, 2, "Subasta de demostración adjudicada", token,
            (vendedorDos.Id, 2), (comprador.Id, 3));
        var adjudicada = new SubastaSimulada { ArticuloId = cerrada.ArticuloId, AbreEn = ahora.AddDays(-5),
            CierraEn = ahora.AddDays(-2), Estado = 2, PrecioInicial = 420, IncrementoMinimo = 25,
            OperacionId = operacionSubasta.OperacionId };
        db.Add(adjudicada);
        db.Add(Cumplido(operacionSubasta.OperacionId, comprador.Id, vendedorDos.Id, 520, ahora.AddDays(-2), true));
        auditoria.Agregar(new EventoAuditoria { AccionCodigo = 207, OperacionAfectadaId = operacionSubasta.OperacionId });
        await db.SaveChangesAsync(token);
        db.Add(new PujaSimulada { SubastaId = adjudicada.SubastaId, UsuarioId = comprador.Id, Importe = 520, PresentadaEn = ahora.AddDays(-3) });

        var calificacion = new Calificacion { OperacionId = operacionCompra.OperacionId, EvaluadorUsuarioId = comprador.Id,
            EvaluadoUsuarioId = vendedorDos.Id, Estrellas = 5, PublicadaEn = ahora };
        db.Add(calificacion);
        var reporte = new Reporte { DenuncianteUsuarioId = comprador.Id, MotivoCodigo = 3, PublicacionReportadaId = compra.PublicacionId,
            RegistradoEn = ahora, Estado = 1, Descripcion = "Reporte ficticio para revisar la descripción del producto." };
        db.Add(reporte);
        await db.SaveChangesAsync(token);
        var resena = new Resena { CalificacionId = calificacion.CalificacionId,
            TextoResena = "La descripción coincidió con lo que esperaba del artículo." };
        db.Add(resena);
        auditoria.Agregar(new EventoAuditoria { AccionCodigo = 501, ActorUsuarioId = comprador.Id, CalificacionAfectadaId = calificacion.CalificacionId });
        auditoria.Agregar(new EventoAuditoria { AccionCodigo = 301, ActorUsuarioId = comprador.Id, ReporteAfectadoId = reporte.ReporteId });
        await db.SaveChangesAsync(token);
        auditoria.Agregar(new EventoAuditoria { AccionCodigo = 502, ActorUsuarioId = comprador.Id, ResenaAfectadaId = resena.ResenaId });

        await EventoAsync(1, "Atlético del Valle", "Club Costa Norte", ahora.AddDays(5), null, token);
        await EventoAsync(2, "Halcones del Centro", "Linces de la Sierra", ahora.AddDays(8), null, token);
        await EventoAsync(3, "Lucía Prado", "Renata Vega", ahora.AddDays(12), null, token);
        await EventoAsync(1, "Unión del Lago", "Rayo del Sur", ahora.AddDays(-4), 2, token);
        await db.SaveChangesAsync(token);
        await tx.CommitAsync(token);
    }

    private async Task<Usuario> CrearCuentaAsync(string alias, string nombre, string rol)
    {
        var cuenta = new Usuario { UserName = $"demo-mercado-{alias}", NombreVisible = nombre,
            Email = $"mercado-{alias}@example.invalid", EstadoCuenta = 1, EstadoVerificacion = 0, LockoutEnabled = true };
        var clave = $"Demo1!{Convert.ToHexString(RandomNumberGenerator.GetBytes(24))}";
        Exigir(await usuarios.CreateAsync(cuenta, clave));
        Exigir(await usuarios.AddToRolesAsync(cuenta, [InicializacionRoles.UsuarioRegistrado, rol]));
        return cuenta;
    }

    private static void Exigir(IdentityResult resultado)
    {
        if (!resultado.Succeeded)
            throw new InvalidOperationException("No se confirmó la cuenta ficticia: " + string.Join(", ", resultado.Errors.Select(e => e.Code)));
    }

    private async Task<int> CategoriaAsync(string nombre, CancellationToken token)
    {
        var categoria = await db.Set<CategoriaArticulo>().SingleOrDefaultAsync(c => c.Nombre == nombre, token);
        if (categoria is null)
        {
            categoria = new CategoriaArticulo { Nombre = nombre };
            db.Add(categoria);
            await db.SaveChangesAsync(token);
        }
        return categoria.CategoriaArticuloId;
    }

    private async Task<ArticuloSimulado> ArticuloAsync(Usuario vendedor, int categoria, byte modalidad, string titulo,
        string descripcion, string imagen, decimal? precio, CancellationToken token)
    {
        var articulo = new ArticuloSimulado { Publicacion = new PublicacionSimulada { AutorUsuarioId = vendedor.Id,
            Titulo = titulo, Descripcion = descripcion, EstadoVisibilidad = 1 }, CategoriaArticuloId = categoria,
            Imagen = imagen, Modalidad = modalidad, Precio = precio };
        db.Add(articulo);
        await db.SaveChangesAsync(token);
        auditoria.Agregar(new EventoAuditoria { AccionCodigo = 202, ActorUsuarioId = vendedor.Id, PublicacionAfectadaId = articulo.PublicacionId });
        return articulo;
    }

    private async Task EventoAsync(byte deporte, string local, string visitante, DateTime fecha, byte? resultado, CancellationToken token)
    {
        var evento = new EventoDeportivoSimulado { Deporte = deporte, Local = local, Visitante = visitante,
            ComienzaEn = fecha, CierraEn = fecha.AddMinutes(-5), Imagen = Controladores.DeportesController.ImagenDeporte(deporte) };
        db.Add(evento);
        await db.SaveChangesAsync(token);
        db.AddRange(new OpcionPronostico { EventoDeportivoId = evento.EventoDeportivoId, NumeroOpcion = 1, Etiqueta = local, Cuota = 1.85m },
            new OpcionPronostico { EventoDeportivoId = evento.EventoDeportivoId, NumeroOpcion = 2, Etiqueta = visitante, Cuota = 2.15m });
        if (deporte == 1)
            db.Add(new OpcionPronostico { EventoDeportivoId = evento.EventoDeportivoId, NumeroOpcion = 3, Etiqueta = "Empate", Cuota = 3.10m });
        await db.SaveChangesAsync(token);
        evento.Resultado = resultado;
    }

    private static CumplimientoOperacionSimulada Cumplido(int id, string comprador, string vendedor,
        decimal importe, DateTime acuerdo, bool subasta) => new()
    {
        OperacionId = id, Importe = importe, AcordadaEn = acuerdo, PagoVenceEn = subasta ? acuerdo.AddHours(72) : null,
        PagadaEn = acuerdo.AddHours(1), ConfirmadorPagoId = comprador, EnvioVenceEn = acuerdo.AddHours(73),
        EnviadaEn = acuerdo.AddHours(2), ConfirmadorEnvioId = vendedor, ReferenciaEnvio = $"ENVIO-DEMO-{Guid.NewGuid():N}",
        EntregaVenceEn = acuerdo.AddHours(2).AddDays(7), EntregadaEn = acuerdo.AddHours(3), ConfirmadorEntregaId = comprador
    };
}

