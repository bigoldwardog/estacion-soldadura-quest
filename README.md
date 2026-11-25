# Estación de soldadura VR

Primera práctica de seguridad en Unity 6000.3.29f1, para Meta Quest 2 y 3 con mandos Touch. El taller low poly se genera al iniciar la escena.

## Controles en Quest

- Acerca cualquiera de los mandos a la máscara y mantén presionado el botón lateral (grip). Llévala a tu cara hasta que se equipe. Para retirarla, acerca la mano libre a la cara y presiona el grip.
- Usa el grip de la mano libre para agarrar y lanzar una placa. El soporte a la derecha del panel tiene tres patrones adicionales. Deja una placa boca arriba sobre la mesa para soldarla. Cada una conserva su avance aunque la muevas.
- Acerca un mando a la antorcha y sujétala con el grip. Acerca la boquilla a la ranura de la placa y mantén el gatillo mientras la recorres.
- Con la máscara puesta, el arco y las chispas indican el contacto. El cordón cambia de color y el panel muestra el avance. Al completarlo, el panel indica que terminaste.
- Sin máscara, el arco y las chispas se ven intensos alrededor de la boquilla. La máscara oscurece un poco la vista y atenúa el arco y las chispas. El cordón solo avanza con la máscara puesta.
- Pulsa B o Y para devolver todas las placas a sus posiciones iniciales y reiniciar sus cordones.

## Abrir y compilar

1. Agrega esta carpeta a Unity Hub y ábrela con Unity **6000.3.29f1**. La instalación requiere Android Build Support, Android SDK & NDK Tools y OpenJDK.
2. Abre `Assets/Practica.unity`. Si la escena aún no existe, ejecuta **Soldadura → Preparar proyecto Quest** después de que Unity importe los paquetes.
3. Elige **Soldadura → Abrir y probar práctica**. Unity abrirá la escena en modo Play y generará el taller. En la pestaña Game, pulsa **M** para equipar la máscara y **T** para tomar la antorcha. Mantén clic izquierdo mientras recorres la ranura con el cursor. **1–4** cambia entre recta, ángulo, zigzag y arco. **R** reinicia.
4. Selecciona **Android** en Build Profiles y ejecuta **Soldadura → Compilar APK**. La salida predeterminada es `Builds/SoldaduraQuest.apk`.

El APK se instala por USB con el modo desarrollador habilitado en el visor. Con ADB, usa `adb devices` y `adb install -r Builds/SoldaduraQuest.apk`. Abre la app desde **Orígenes desconocidos**. Si están conectados ambos visores, indica el número de serie con `adb -s SERIE install -r Builds/SoldaduraQuest.apk`.

## Prueba presencial

| Comprobación | Quest 2 | Quest 3 |
| --- | --- | --- |
| Arranque inmersivo, imagen en ambos ojos y seguimiento de cabeza y mandos | Pendiente | Pendiente |
| Tomar la antorcha y disparar sobre la placa sin máscara. El arco y las chispas se ven intensos y el avance sigue en 0 %. | Pendiente | Pendiente |
| Equipar la máscara y completar el cordón. La vista se oscurece ligeramente, las chispas se atenúan y el marcador llega al 100 %. | Pendiente | Pendiente |
| Reiniciar con B o Y y repetir el ejercicio. | Pendiente | Pendiente |
