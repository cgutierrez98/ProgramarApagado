# ProgramarApagado

Aplicación WPF ligera y moderna para programar acciones de energía en Windows (apagar, reiniciar, suspender, hibernar o bloquear sesión).

## Funciones principales

- **Acciones de energía**: Apagar equipo, Reiniciar equipo, Suspender, Hibernar y Bloquear sesión.
- **Dos modos de programación**:
  - **Temporizador**: selecciona horas, minutos y segundos (o usa los accesos rápidos de 15, 30, 60 y 120 min).
  - **Hora exacta**: elige la hora y minuto concretos; si ya pasó hoy, se programa automáticamente para mañana.
- **Cuenta atrás precisa**: basada en marca temporal (`DateTimeOffset`), con vista previa de la hora exacta estimada y progreso sincronizado en la barra de tareas de Windows.
- **Controles en marcha**: pausa/reanuda la cuenta atrás o pospone con **+5 min** y **+15 min** desde la ventana o desde el icono de la bandeja del sistema.
- **Opción de forzar cierre**: evita que aplicaciones abiertas con cambios sin guardar bloqueen el apagado o reinicio.
- **Aviso previo**: notificación en la bandeja del sistema al faltar menos de 60 segundos, junto con cambio visual de urgencia (ámbar < 5 min, rojo < 1 min).
- **Actualización automática**: integrada con [Velopack](https://velopack.io/) y GitHub Releases. Consulta automáticamente nuevas versiones en segundo plano y permite actualizar con un solo clic (con soporte para actualizaciones delta ligeras y reinicio automático).
- **Tema adaptable**: alterna entre **Automático (Windows)**, **Claro** y **Oscuro**, incluyendo la barra de título nativa de Windows.
- **Instancia única y segundo plano**: si minimizas la app (o la cierras con una cuenta atrás activa), continúa en la bandeja; abrirla de nuevo restaura la ventana existente.
- **Atajos de teclado**: `Enter` para programar, `Esc` para cancelar.

## Notas técnicas

- La configuración (último modo, duración, acción, tema y opción de forzado) se guarda en `%LocalAppData%\ProgramarApagado\settings.json`.
- Al llegar a cero, ejecuta la acción mediante Win32 (`ExitWindowsEx`, `SetSuspendState`, `LockWorkStation`) con respaldo en `shutdown.exe` para apagado y reinicio.
- Requiere .NET 9 SDK (`net9.0-windows`).

## Compilación y publicación

```powershell
dotnet build
dotnet publish -c Release -r win-x64 --self-contained true
```

El flujo de GitHub Actions (`.github/workflows/release.yml`) se ejecuta al subir un tag `v*` (por ejemplo, `v1.1.0`) y genera con **Velopack**:

- Instalador profesional (`ProgramarApagado-win-Setup.exe`) con accesos directos y desinstalador en Windows.
- Paquete portable (`ProgramarApagado-win-Portable.zip`).
- Paquetes completos y delta (`.nupkg`) junto con los manifiestos de autoactualización en GitHub Releases.
