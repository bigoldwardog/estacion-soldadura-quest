# Estado de entrega E4

Rama de trabajo `codex/e4-rubrica-completa`, sobre `entrega-e4`. Los issues #1–#6 son los del repositorio anterior y se usan como requisitos. Las ramas originales del nuevo repositorio se conservan.

| Requisito | Implementación | Comprobación disponible | Prueba en Quest pendiente |
| --- | --- | --- | --- |
| #1 · Passthrough | OVRManager + OVRPassthroughLayer Underlay, fondo transparente, ocultación del entorno virtual en modo libre | Configuración y compilación Android | Visión de sala y permisos |
| #2 · Luz y contacto | Shader opaco de sombreado direccional estático, sombras suaves compartidas para placas y herramientas | Arranque de escena y shaders | Contraste e integración con luz de sala |
| #3 · Optimización | Materiales compartidos, 8 chispas reutilizadas, batching de mallas fijas, variantes stereo instancing | Compilación y revisión de geometría | Coste real CPU/GPU, 72 FPS sostenidos |
| #4 · MRUK y oclusión | MRUK 85, mesas clasificadas, malla global de profundidad y respaldo de superficies | Código contra API del paquete oficial | Sala nueva, escaneo, malla y oclusión |
| #5 · Método | CSV por ventanas y JSON por resultado, extracción ADB y resumen reproducible | Pruebas del cálculo de FPS | Comparación controlada con la base |
| #6 · Validación en sala | APK ARM64/IL2CPP y recorrido de aceptación | Generación del APK en PC | Instalación, Space Setup, rendimiento y demostración |
| C1 · Producto | Inicio clásico/libre, alternativa manual, restauración de ancla, mensajes de error | Pruebas de arranque y colisión | Abrir y completar práctica en Quest 3 |
| C2 · Técnica y precauciones | Ángulo, separación, trayectoria, ritmo, flujo, máscara y controles de altura | Pruebas independientes del motor | Calibrar tolerancias con docente |
| C3 · Interacción | Grip por mano, gatillo, haptics, audio, UI con fondo contrastado; altura simulada sin locomoción | Escena en PC | Tamaño angular, alcance y comodidad |
| C4 · Integración | MRUK + anclas persistentes con limpieza, permiso espacial y recuperación | Compilación de APIs y estados sin casco | Reabrir, relocalizar y cambiar de sala |
| C5 · Defensa | Guion de 7 min, preguntas de código y límites técnicos | Revisión del guion y controles | Ensayo cronometrado y grabación real |

## Decisiones técnicas

La estación se genera por código al arrancar. No contiene los lightmaps del proyecto anterior. El shader Taller/Color aproxima luz direccional y ambiente sin luces dinámicas. Se conserva la alternativa de textura/sombra suave del issue #2, adaptada al proyecto procedural. El horneado de la escena anterior no se presenta como prueba de esta versión.

Las anclas de AR Foundation y el guardado nativo de Quest recuerdan una ubicación, no siguen una mesa que alguien mueva. El ancla solo se acepta tras localizarse, cerca del usuario y sin objetos sostenidos. Si no se recupera, se ofrece escaneo o colocación manual. Una superficie colocada manualmente es un rectángulo estimado, no evidencia de detección automática.

La oclusión usa información espacial de la habitación. Las manos dinámicas requieren una solución de profundidad adicional y no están garantizadas por esta malla. El shader escribe profundidad antes que la estación y soporta ambos ojos.

La evaluación técnica se mantiene porque C2 de E4 la exige. Las infracciones preventivas impiden aprobar aunque haya cobertura completa y técnica suficiente. Los límites son didácticos, configurados en PracticeScore.cs, y requieren validación del docente.

## Aceptación física

1. Instalar el APK y abrir en Quest 3, sin Link. Registrar versión y frecuencia efectiva.
2. Denegar acceso espacial. Comprobar que A permite colocar manualmente sin bloquear la aplicación.
3. En una sala sin configurar, permitir acceso y pulsar X. Guardar la sala y escoger o medir una mesa.
4. Completar colocación, esperar la confirmación de ancla guardada, cerrar la app y reabrir en la misma sala. Confirmar recuperación del ancla y colisión. Repetir mirando inicialmente hacia otra dirección, estando a menos de 3 m del ancla.
5. Cambiar a otra sala. Si la posición no se localiza, usar la alternativa y guardar una nueva.
6. Poner una superficie escaneada delante de un objeto virtual. Revisar ambos ojos y aberturas.
7. Intentar un arco sin máscara. Equiparla y terminar: debe rechazarse. Reiniciar, repetir protegido y comprobar las métricas.
8. En modo clásico, activar altura. Intentar antes de verificar arnés/conexión, revisar infracción y repetir tras reiniciar.
9. Perder seguimiento de un mando, soltar herramientas, pausar y reanudar. El arco debe interrumpirse y exigir soltar el gatillo.
10. Comparar base y entrega en el mismo visor con el overlay del compositor. Repetir 3 recorridos de inicio, objetos y arco. Registrar el peor segundo y cualquier bloqueo.
11. Copiar CSV/JSON y grabar un recorrido de dos minutos. Completar RENDIMIENTO.md con datos reales.

## Pruebas realizadas en PC

El detalle y la captura están en [Docs/Verificacion](Docs/Verificacion/README.md). Las pruebas independientes pasaron 19 comprobaciones. Unity compiló los scripts y ejecutó las pruebas de escena y colisión. La geometría del ensayo quedó por debajo del presupuesto de 200.000 triángulos de mallas, sin incluir la sala real.

El [APK final](Entrega/README.md) compiló correctamente desde `632b8cc950a8`. Se verificaron la integridad ZIP, ARM64, versión 0.4.1 (401), mínimo API 32, objetivo API 34 y los permisos de escena y anclas, con passthrough requerido. Instalarlo y medirlo en Quest sigue siendo un paso físico pendiente.
