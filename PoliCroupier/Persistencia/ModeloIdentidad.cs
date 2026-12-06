using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PoliCroupier.Dominio;

namespace PoliCroupier.Persistencia;

public sealed partial class ContextoPoliCroupier
{
    private static void ConfigurarIdentidad(ModelBuilder modelo)
    {
        var usuario = modelo.Entity<Usuario>();
        usuario.ToTable("Usuario", tabla =>
        {
            tabla.HasCheckConstraint("CK_Usuario_CantidadIntentosFallidosNoNegativa", "[CantidadIntentosFallidos] >= 0");
            tabla.HasCheckConstraint("CK_Usuario_EstadoCuentaPermitido", "[EstadoCuenta] IN (0, 1)");
            tabla.HasCheckConstraint("CK_Usuario_EstadoVerificacionPermitido", "[EstadoVerificacion] IN (0, 1, 2)");
            tabla.HasCheckConstraint("CK_Usuario_FechaActualizacionVerificacionCoherente",
                "[EstadoVerificacion] = 0 OR [FechaActualizacionVerificacion] IS NOT NULL");
        });
        usuario.HasKey(entidad => entidad.Id).HasName("PK_Usuario");
        usuario.Property(entidad => entidad.Id).HasColumnName("UsuarioId").HasMaxLength(128);
        usuario.Property(entidad => entidad.UserName).HasColumnName("NombreUsuario").IsRequired();
        usuario.Property(entidad => entidad.NormalizedUserName).HasColumnName("NombreUsuarioNormalizado").IsRequired();
        usuario.Property(entidad => entidad.Email).HasColumnName("CorreoElectronico").IsRequired();
        usuario.Property(entidad => entidad.NormalizedEmail).HasColumnName("CorreoElectronicoNormalizado").IsRequired();
        usuario.Property(entidad => entidad.EmailConfirmed).HasColumnName("CorreoConfirmado")
            .HasDefaultValue(false, "DF_Usuario_CorreoConfirmado");
        usuario.Property(entidad => entidad.PasswordHash).HasColumnName("ResumenCriptograficoContrasena").IsRequired();
        usuario.Property(entidad => entidad.SecurityStamp).HasColumnName("SelloSeguridad");
        usuario.Property(entidad => entidad.ConcurrencyStamp).HasColumnName("SelloConcurrencia");
        usuario.Property(entidad => entidad.PhoneNumber).HasColumnName("NumeroTelefono");
        usuario.Property(entidad => entidad.PhoneNumberConfirmed).HasColumnName("TelefonoConfirmado")
            .HasDefaultValue(false, "DF_Usuario_TelefonoConfirmado");
        usuario.Property(entidad => entidad.TwoFactorEnabled).HasColumnName("AutenticacionDosFactoresHabilitada")
            .HasDefaultValue(false, "DF_Usuario_AutenticacionDosFactoresHabilitada");
        usuario.Property(entidad => entidad.LockoutEnd).HasColumnName("FinBloqueo").HasColumnType("datetimeoffset(7)");
        usuario.Property(entidad => entidad.LockoutEnabled).HasColumnName("BloqueoHabilitado")
            .HasDefaultValue(true, "DF_Usuario_BloqueoHabilitado");
        usuario.Property(entidad => entidad.AccessFailedCount).HasColumnName("CantidadIntentosFallidos")
            .HasDefaultValue(0, "DF_Usuario_CantidadIntentosFallidos");
        usuario.Property(entidad => entidad.NombreVisible).HasMaxLength(150);
        usuario.Property(entidad => entidad.EstadoVerificacion).HasDefaultValue((byte)0, "DF_Usuario_EstadoVerificacion");
        usuario.Property(entidad => entidad.FechaActualizacionVerificacion).HasColumnType("datetime2(3)");
        usuario.HasIndex(entidad => entidad.NormalizedUserName)
            .IsUnique().HasDatabaseName("UX_Usuario_NombreUsuarioNormalizado");
        usuario.HasIndex(entidad => entidad.NormalizedEmail)
            .IsUnique().HasDatabaseName("UX_Usuario_CorreoElectronicoNormalizado");

        var rol = modelo.Entity<Rol>();
        rol.ToTable("Rol");
        rol.HasKey(entidad => entidad.Id).HasName("PK_Rol");
        rol.Property(entidad => entidad.Id).HasColumnName("RolId").HasMaxLength(128);
        rol.Property(entidad => entidad.Name).HasColumnName("NombreRol").IsRequired();
        rol.Property(entidad => entidad.NormalizedName).HasColumnName("NombreRolNormalizado").IsRequired();
        rol.Property(entidad => entidad.ConcurrencyStamp).HasColumnName("SelloConcurrencia");
        rol.HasIndex(entidad => entidad.NormalizedName).IsUnique().HasDatabaseName("UX_Rol_NombreRolNormalizado");

        var asignacion = modelo.Entity<IdentityUserRole<string>>();
        asignacion.ToTable("UsuarioRol");
        asignacion.HasKey(entidad => new { entidad.UserId, entidad.RoleId }).HasName("PK_UsuarioRol");
        asignacion.Property(entidad => entidad.UserId).HasColumnName("UsuarioId").HasMaxLength(128);
        asignacion.Property(entidad => entidad.RoleId).HasColumnName("RolId").HasMaxLength(128);
        asignacion.HasIndex(entidad => entidad.RoleId).HasDatabaseName("IX_UsuarioRol_RolId");
        ReferenciaUsuario(asignacion, "FK_UsuarioRol_Usuario_UsuarioId");
        ReferenciaRol(asignacion, "FK_UsuarioRol_Rol_RolId");

        var declaracionRol = modelo.Entity<IdentityRoleClaim<string>>();
        declaracionRol.ToTable("DeclaracionRol");
        declaracionRol.HasKey(entidad => entidad.Id).HasName("PK_DeclaracionRol");
        declaracionRol.Property(entidad => entidad.Id).HasColumnName("DeclaracionRolId").UseIdentityColumn();
        declaracionRol.Property(entidad => entidad.RoleId).HasColumnName("RolId").HasMaxLength(128);
        declaracionRol.Property(entidad => entidad.ClaimType).HasColumnName("TipoDeclaracion");
        declaracionRol.Property(entidad => entidad.ClaimValue).HasColumnName("ValorDeclaracion");
        declaracionRol.HasIndex(entidad => entidad.RoleId).HasDatabaseName("IX_DeclaracionRol_RolId");
        ReferenciaRol(declaracionRol, "FK_DeclaracionRol_Rol_RolId");

        var declaracionUsuario = modelo.Entity<IdentityUserClaim<string>>();
        declaracionUsuario.ToTable("DeclaracionUsuario");
        declaracionUsuario.HasKey(entidad => entidad.Id).HasName("PK_DeclaracionUsuario");
        declaracionUsuario.Property(entidad => entidad.Id).HasColumnName("DeclaracionUsuarioId").UseIdentityColumn();
        declaracionUsuario.Property(entidad => entidad.UserId).HasColumnName("UsuarioId").HasMaxLength(128);
        declaracionUsuario.Property(entidad => entidad.ClaimType).HasColumnName("TipoDeclaracion");
        declaracionUsuario.Property(entidad => entidad.ClaimValue).HasColumnName("ValorDeclaracion");
        declaracionUsuario.HasIndex(entidad => entidad.UserId).HasDatabaseName("IX_DeclaracionUsuario_UsuarioId");
        ReferenciaUsuario(declaracionUsuario, "FK_DeclaracionUsuario_Usuario_UsuarioId");

        var acceso = modelo.Entity<IdentityUserLogin<string>>();
        acceso.ToTable("AccesoExternoUsuario");
        acceso.HasKey(entidad => new { entidad.LoginProvider, entidad.ProviderKey }).HasName("PK_AccesoExternoUsuario");
        acceso.Property(entidad => entidad.LoginProvider).HasColumnName("ProveedorAcceso").HasMaxLength(128);
        acceso.Property(entidad => entidad.ProviderKey).HasColumnName("IdentificadorExterno").HasMaxLength(128);
        acceso.Property(entidad => entidad.ProviderDisplayName).HasColumnName("NombreVisibleProveedor");
        acceso.Property(entidad => entidad.UserId).HasColumnName("UsuarioId").HasMaxLength(128);
        acceso.HasIndex(entidad => entidad.UserId).HasDatabaseName("IX_AccesoExternoUsuario_UsuarioId");
        ReferenciaUsuario(acceso, "FK_AccesoExternoUsuario_Usuario_UsuarioId");

        var credencial = modelo.Entity<IdentityUserToken<string>>();
        credencial.ToTable("CredencialUsuario");
        credencial.HasKey(entidad => new { entidad.UserId, entidad.LoginProvider, entidad.Name }).HasName("PK_CredencialUsuario");
        credencial.Property(entidad => entidad.UserId).HasColumnName("UsuarioId").HasMaxLength(128);
        credencial.Property(entidad => entidad.LoginProvider).HasColumnName("ProveedorCredencial").HasMaxLength(128);
        credencial.Property(entidad => entidad.Name).HasColumnName("NombreCredencial").HasMaxLength(128);
        credencial.Property(entidad => entidad.Value).HasColumnName("ValorCredencial");
        ReferenciaUsuario(credencial, "FK_CredencialUsuario_Usuario_UsuarioId");
    }

    private static void ReferenciaUsuario<T>(EntityTypeBuilder<T> entidad, string nombre) where T : class =>
        entidad.HasOne<Usuario>().WithMany()
            .HasForeignKey(nameof(IdentityUserRole<string>.UserId))
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName(nombre);

    private static void ReferenciaRol<T>(EntityTypeBuilder<T> entidad, string nombre) where T : class =>
        entidad.HasOne<Rol>().WithMany()
            .HasForeignKey(nameof(IdentityUserRole<string>.RoleId))
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName(nombre);
}
