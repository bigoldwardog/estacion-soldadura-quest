# Entrega E4

[Descargar APK](SoldaduraQuest-E4.apk) · versión 0.4.1 (401).

Compilado con Unity 6000.3.30f1 desde el código `632b8cc950a8`, en la rama `codex/e4-rubrica-completa`. Android ARM64, IL2CPP, mínimo API 32 y objetivo API 34. Identificador: `cl.taller.soldadurae4`.

Instalación con el visor conectado y depuración USB autorizada:

```powershell
adb install -r Entrega/SoldaduraQuest-E4.apk
```

Elegir A para taller clásico o X para colocación libre. En colocación persistente, esperar la confirmación de ancla guardada antes de cerrar la aplicación. Si no hay sala configurada o se deniega el acceso espacial, usar la colocación manual.

El APK compiló correctamente y se comprobaron su manifiesto y la integridad ZIP. **No está probado en Quest**: quedan pendientes FPS sostenidos, passthrough, oclusión, comodidad y recuperación de anclas entre sesiones. El protocolo está en [REQUISITOS-E4.md](../REQUISITOS-E4.md).

El hash del archivo está en [SHA256.txt](SHA256.txt).
