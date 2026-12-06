# Poli Croupier — casi Final

Aplicación académica de comercio, subastas y pronósticos deportivos simulados con moderación y reputación. La app usa ASP.NET Core MVC, .NET 10, Entity Framework Core y SQL Server. La suite de integración vive en `PruebasPoliCroupier`.

## Preparar una instalación local

1. Instala el SDK de .NET 10 y configura una instancia de SQL Server.
2. Define `ConnectionStrings:PoliCroupier` en Secretos de usuario o mediante `ConnectionStrings__PoliCroupier`. Usa una base local independiente para desarrollo.
3. Configura en Secretos de usuario `Gmail:Correo` y `Gmail:ContrasenaAplicacion` para el envío de códigos. Configura `Acceso:VersionClave` y la clave Base64 correspondiente, por ejemplo `Acceso:Claves:1` si seleccionaste la versión 1. Genera una clave aleatoria de al menos 32 bytes.
4. Desde la raíz, ejecuta en PowerShell:

```powershell
$env:ASPNETCORE_ENVIRONMENT = 'Development'
dotnet dev-certs https --trust
dotnet tool restore
dotnet build PoliCroupier
dotnet tool run dotnet-ef -- database update --project PoliCroupier
dotnet run --project PoliCroupier -- --urls https://localhost:7245
```

Abre [Poli Croupier](https://localhost:7245/). La migración usa la conexión configurada. Si quieres preparar un catálogo ficticio en una base local dedicada, ejecuta la aplicación con el argumento `--preparar-mercado`. El inicializador individual `--crear-primer-administrador` exige el catálogo `PoliCroupier_Demostracion`.

## Pruebas

La suite requiere una base SQL Server separada llamada `PoliCroupier_Pruebas`. Configura la conexión en `ConnectionStrings__PruebasPoliCroupier` para la sesión y ejecuta:

```powershell
dotnet run --project PruebasPoliCroupier -- --ejecutar
```

La suite aplica migraciones y genera registros ficticios en esa base de pruebas.
