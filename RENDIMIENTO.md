# Rendimiento en Quest

Medición parcial en dispositivo. El editor, la frecuencia solicitada y los tiempos de compilación no son pruebas de FPS sostenidos.

| Momento | Base a32abc6 | Entrega E4 | Prueba |
| --- | ---: | ---: | --- |
| Inicio tras cargar | — | — | Misma orientación inicial |
| Cuatro placas visibles | — | — | Incluir panel y soporte |
| Arco activo | — | — | Misma placa, máscara y recorrido |
| Peor segundo | — | — | Mínimo del recorrido |

## Protocolo

1. Registrar modelo, sala, versión, frecuencia efectiva y estado de grabación. Usar el mismo visor y frecuencia para comparar la base y la entrega en taller virtual. Medir la sala mixta por separado.
2. Usar el overlay de rendimiento del visor en ambas versiones. Repetir tres veces un recorrido de igual duración. Registrar caídas y bloqueos.
3. El contador de la aplicación usa ventanas de aproximadamente un segundo. Con USB y ADB en PowerShell, recuperar las muestras con **adb logcat -d -s Unity | Select-String -SimpleMatch '[Taller]'**. El mínimo acumulado incluye el arranque. Calcular también el peor segundo dentro del recorrido. El contador complementa al del compositor.
4. Verificar más de 72 FPS durante toda la interacción. Si el visor sigue a 72 Hz, documentar la limitación. Un promedio alto puede ocultar caídas.

## Decisiones por contrastar

Se reutilizan materiales y ocho chispas. Los sonidos se generan una sola vez y el panel de métricas se actualiza cada 120 ms. Los apoyos usan seis planos transparentes en lugar de mapas de sombras dinámicos. La malla de sala solo escribe profundidad. Se solicita la frecuencia disponible más baja por encima de 72,5 Hz. El visor puede rechazarla. La composición de la sala, el texto y las transparencias tienen coste. No se atribuyen ganancias sin comparar capturas.

## Aceptación

- Probar A sin sala, reabrir y comprobar la recuperación física. En otra sala probar X con mesa detectada, denegar permisos en una prueba independiente y verificar la alternativa manual. Observar la oclusión detrás de una superficie escaneada.
- Intentar un arco sin máscara, equiparla y terminar. Debe quedar rechazado. Reiniciar y repetir correctamente. Comparar con una pasada demasiado rápida.
- En altura, intentar antes de confirmar ambos bloques, revisar la infracción y repetir tras reiniciar. Comprobar audio, vibración, contraste y comodidad.
- Repetir en Quest 3 si está disponible y registrar diferencias.

## Primera prueba en Quest 2 (versión anterior al rediseño del panel)

Soldadura XR E4 arrancó en el visor y solicitó 80 Hz con respuesta positiva. El mínimo acumulado de la aplicación desde el arranque fue 9,1 FPS, incluyendo la inicialización. El archivo FPS-Quest2.csv conserva las ventanas recuperadas del registro de Unity. Hay intervalos sin captura. El indicador de arco corresponde al instante de cada muestra.

Sin arco · 49 muestras, media 79.8 FPS, mínimo 79.8 y máximo 79.8.
Con arco · pendiente de captura.

Falta comparar con el original en condiciones equivalentes y validar la sesión completa con overlay.

## Quest 2 con el panel actualizado · 15 de diciembre

APK del commit 43c7859, instalado sobre Soldadura XR E4. Frecuencia solicitada y aceptada de 80 Hz. El mínimo acumulado desde el arranque fue 2,3 FPS. El archivo [FPS-Quest2-panel.csv](FPS-Quest2-panel.csv) recoge muestras de la aplicación entre las 15:45:10.020 y las 15:47:02.736 según el reloj del visor. El estado del arco corresponde al último fotograma de cada ventana.

| Estado al muestrear | Muestras | Media FPS | Mínimo FPS | Máximo FPS |
|---|---:|---:|---:|---:|
| Sin arco | 94 | 78.8 | 2.3 | 79.8 |
| Arco activo | 0 | — | — | — |

El mínimo acumulado puede incluir intervalos previos a la captura. Falta una comparación controlada con la aplicación original y con el contador del compositor.

## Prueba de colisión en Unity · 15 de diciembre

TableChecks.Verify simuló 120 pasos de 10 ms con una mesa de 1,20 × 0,70 m, girada 37° y situada a 0,83 m de altura. Con MeshCollider y con BoxCollider, el centro de la placa quedó a 0,842 m y el del objeto a 0,880 m. El cuerpo colocado fuera del borde cayó por debajo del tablero en ambos casos. Son datos de física en el editor con un contorno sintético. La detección de la sala requiere comprobación en Quest.

## Rama de cierre de rúbrica

Las mediciones anteriores se conservan como evidencia histórica de sus respectivos commits. No prueban el rendimiento de codex/e4-rubrica-completa, que integra MRUK y modifica anclas, oclusión y muestreo.

La versión nueva exporta CSV a `Android/data/cl.taller.soldadurae4/files/Evidencia/`. El muestreo se ejecuta también durante menú y calibración. Las primeras ventanas se marcan como calentamiento durante 5 s. Se registra el tiempo de cuadro máximo y el percentil 95 para no ocultar bloqueos con un promedio.

Extraer con `Tools/Recoger-Evidencia.ps1` y resumir con `python Tools/resumir_fps.py <archivo.csv>`. La fase de arco indica que hubo arco en al menos un fotograma de la ventana. La frecuencia consultada al subsistema XR se registra junto a cada muestra. Complementar con el overlay del compositor.

| Momento del recorrido | FPS antes | FPS después | Qué se optimizó |
| --- | ---: | ---: | --- |
| Escena inicial | — | — | Pendiente comparación |
| Con todos los objetos visibles | — | — | Mallas fijas agrupadas y materiales compartidos |
| Durante la interacción / soldadura | — | — | Chispas reutilizadas y panel actualizado a intervalos |
| **Peor momento** | — | — | Registrar el peor segundo y el cuadro más largo |

No hay mediciones de esta rama en Quest. Los valores se completan al ejecutar ambos APK en las mismas condiciones.
