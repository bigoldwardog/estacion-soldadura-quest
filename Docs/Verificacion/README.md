# Comprobaciones sin visor

Verificadas en Unity 6000.3.30f1 y Windows, con la rama nueva.

- Compilación C# sin errores tras declarar los módulos requeridos por Meta XR Core.
- 19 comprobaciones independientes de puntuación y agregación de FPS.
- Resumen CSV comprobado con calentamiento y una caída simulada.
- Arranque en Play con cuatro placas y una sola cámara activa.
- Shaders compatibles con el dispositivo gráfico de este PC.
- Infracción sin máscara conservada tras equiparla.
- Reinicio que conserva máscara y exige verificar otra vez el arnés.
- Colisión de placa y herramienta, caída fuera del borde, mesa girada 37°, con MeshCollider y BoxCollider.
- 10.892 triángulos de mallas activas en el conteo conservador del ensayo, incluyendo referencias de mallas compartidas. No incluye texto ni una malla de sala real. UnityStats no reportó draw calls en esta ejecución batch.

La primera ejecución del comprobador encontró una excepción del índice UnityEditor.Search durante su inicialización. El comprobador excluye esa excepción del Editor y sigue capturando las excepciones del código de la aplicación.

![Vista de escritorio generada durante la prueba](escritorio.png)

La captura muestra el taller en PC. No prueba el renderizado estéreo, el passthrough, la persistencia, la oclusión ni los FPS en Quest.

## Compilación Android final

APK generado correctamente desde `632b8cc950a8` con Unity 6000.3.30f1. Integridad ZIP y manifiesto comprobados: ARM64, versión 0.4.1 (401), API mínima 32 y objetivo 34, permisos espaciales y passthrough requerido. Incluye las bibliotecas nativas de MRUK y Meta XR. Archivo e instrucciones en [Entrega](../../Entrega/README.md). Las pruebas Play anteriores corresponden a `d9d934d`; las correcciones posteriores de localización de anclas y origen de seguimiento están incluidas en esta compilación Android, pendientes de ejecución con visor.
