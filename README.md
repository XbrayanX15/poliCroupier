# Poli Croupier

Aplicación académica de comercio, subastas y pronósticos deportivos simulados con moderación y reputación. Utiliza ASP.NET Core MVC, .NET 10, Entity Framework Core y SQL Server.

## Instalación y ejecución local

1. Instala el SDK de .NET 10 y SQL Server Express. Restaura el respaldo autorizado en el catálogo `PoliCroupier` si necesitas recuperar una instalación poblada. Conserva la base existente si ya contiene los datos requeridos.
2. Configura `ConnectionStrings:PoliCroupier` en Secretos de usuario o mediante la variable `ConnectionStrings__PoliCroupier`. Ejemplo para una instancia local: `Server=.\SQLEXPRESS;Database=PoliCroupier;Integrated Security=True;Encrypt=True;TrustServerCertificate=True`. En un servidor con certificado confiable, valida el certificado.
3. Conserva los valores vigentes de `Gmail:Correo`, `Gmail:ContrasenaAplicacion`, `Acceso:VersionClave` y `Acceso:Claves:<versión>` en Secretos de usuario. En una instalación nueva, utiliza una clave HMAC aleatoria de al menos 32 bytes codificada en Base64. Configura `Evidencias:Directorio` e `Identidad:Directorio` si el almacén privado utiliza rutas distintas a las predeterminadas en `%LOCALAPPDATA%\PoliCroupier`.
4. Desde la raíz, ejecuta en PowerShell:

```powershell
$env:ASPNETCORE_ENVIRONMENT = 'Development'
dotnet dev-certs https --trust
dotnet tool restore
dotnet build PoliCroupier
dotnet run --project PoliCroupier --no-build -- --urls https://localhost:7245
```

Abre [Poli Croupier](https://localhost:7245/). En una instalación nueva, antes de iniciar, comprueba el destino y aplica las migraciones con `dotnet tool run dotnet-ef -- database update --project PoliCroupier`. Si ya restauraste la base poblada, verifica primero su historial de migraciones. El comando `--crear-primer-administrador` requiere Development y el catálogo `PoliCroupier`. Utilízalo únicamente para inicializar una instalación sin administrador.

## Recuperación

La recuperación requiere el respaldo de SQL Server, los adjuntos y documentos del almacén privado y la configuración de seguridad autorizada. Mantén esos recursos fuera del repositorio.
