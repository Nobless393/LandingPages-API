# Editor visual del formulario de landings — diseño corto

Fecha: 17/12/2026 · Estado: aprobado por Alexander ("hagámoslo así")

## Por qué
Editar el formulario escribiendo JSON es incómodo. Se quiere un editor que no obligue a tocar JSON, que luzca en el portafolio y que no cambie la API.

## Qué se construye
En el editor de landings, el cuadro de JSON se sustituye por dos pestañas:

- **Campos** (por defecto). Una lista donde cada campo es una fila con:
  - etiqueta (texto),
  - tipo (desplegable con nombres legibles: Texto, Correo, Teléfono, Número, Texto largo, Lista de opciones, Casilla, País, Ciudad, Tipo de documento),
  - casilla "Obligatorio",
  - botones subir, bajar y eliminar.

  Si el tipo es "Lista de opciones", la fila muestra sus opciones: se añaden y se quitan una a una.

  Encima de la lista hay botones de **campos prediseñados**: Nombre, Correo, Teléfono, País y ciudad (añade los dos), Documento, Mensaje, "Acepto recibir novedades" y un campo en blanco.
- **Avanzado (JSON)**. Es el editor de texto que ya existe, sincronizado con la lista.

## Reglas
- El nombre interno (`name`) se genera a partir de la etiqueta: sin tildes, en minúsculas y con `_`. Ejemplo: "Nombre completo" → `nombre_completo`. Si se repite, se le añade `_2`, `_3`… Se muestra en pequeño bajo la fila. Una etiqueta vacía o sin letras da `campo`.
- Un campo prediseñado que ya está en la lista no se vuelve a añadir; su botón aparece desactivado. Se identifica por el nombre: `nombre`, `email`, `telefono`, `pais`/`ciudad`, `tipo_documento`, `mensaje`, `novedades`.
- Errores que impiden guardar:
  - etiqueta vacía,
  - lista de opciones sin opciones,
  - formulario sin campos,
  - campo "Ciudad" sin campo "País".

  Cada error se muestra en su fila (o en general) y "Guardar" se desactiva.
- Sincronización:
  - Cada cambio en la lista reescribe el JSON (formateado).
  - Escribir en la pestaña JSON actualiza la lista si el JSON es válido.
  - Si el JSON no es válido, la pestaña Campos muestra "Corrige el JSON en la pestaña Avanzado para seguir con el editor visual" y "Guardar" sigue desactivado, igual que ahora.
- Una landing existente con JSON roto se abre directamente en la pestaña Avanzado.
- La vista previa de la derecha no cambia y sigue actualizándose en vivo.

## Enfoques considerados
1. **Lista con flechas, prediseñados y JSON avanzado (elegido).** Sin librerías nuevas y accesible con teclado.
2. Arrastrar y soltar (dnd-kit): queda para más adelante.
3. Edición sobre la vista previa: casi el doble de trabajo.

## Fuera de alcance
Plantillas de formulario completas y arrastrar y soltar. La API no cambia.

## Cambios tras la revisión
- **Nombres fijos:** los campos que ya existían al abrir la landing conservan su `name` aunque cambie la etiqueta, para no partir los datos de los leads. Solo los campos nuevos toman el nombre de la etiqueta.
- **Guardado sin pérdidas:** se guarda el JSON tal cual, sin normalizarlo. La forma corta `{"fields":["a"]}` se guarda corta mientras no se toque desde la lista. Si el JSON tiene tipos o propiedades que el editor visual no entiende, se muestra un aviso.
- **Errores en la pestaña JSON:** también se muestran ahí los errores de validación del editor visual.
- **Opciones conservadas:** las opciones de una lista se mantienen aunque se cambie el tipo y se vuelva a "Lista".
