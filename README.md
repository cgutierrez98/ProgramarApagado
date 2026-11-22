# ProgramarApagado

Pequeña aplicación WPF para programar el apagado del equipo tras un tiempo introducido por el usuario.

Cómo usar:

- Introduce horas, minutos y/o segundos.
- Pulsa `Programar` para programar el apagado. La aplicación registra el apagado en Windows desde el primer momento y mantiene una cuenta atrás visual.
- Pulsa `Cancelar` para abortar con `shutdown /a` o desde el icono de la bandeja.
- Si minimizas la ventana, la aplicación sigue disponible en la bandeja del sistema.
- A falta de 60 segundos verás una notificación de aviso en la bandeja.

Notas:

- La última duración elegida y el tema actual se guardan en `%LocalAppData%\ProgramarApagado\settings.json`.
- Si `shutdown` falla, la aplicación intenta registrar una tarea puntual con `schtasks` como respaldo.
- Ejecuta la aplicación como administrador si quieres garantizar permiso para apagar.
- Requiere .NET 9 SDK (o adaptar el TargetFramework en el `.csproj`).

Publicación:

- `dotnet publish -c Release -r win-x64 --self-contained false`
