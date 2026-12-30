# Fondo de Celebración recuperado del PDF de la diseñadora

Fuente: `Invitación web — V4-2.pdf`, página 1, aportado por la usuaria.

`celebracion-composicion-pdf.png` conserva la composición de fondo del PDF: paisaje, rayas con su máscara alfa y degradado inferior. Se extrajo renderizando las capas originales con pypdf y PDFium, sin regenerar ni aclarar la ilustración.

- Región original: x 0–390; y desde el borde superior 1823.754883–2623.754883 puntos.
- Resolución: escala 3, 1170 × 2399 píxeles (redondeo del recorte de PDFium).
- Capas del Form X1: fondo de página y bloques de composición 16–19 (paisaje X5, rayas X6 con máscara E3 y degradado P2 con máscara E4).
- Se excluyeron la tarjeta, títulos, personas, texto, iconos y botones; permanecen como elementos web.
- La tarjeta original usa color RGB 251, 247, 234, alfa 0.72, radio 24 puntos y margen horizontal 20 puntos en el diseño de 390 puntos.
- La tarjeta comienza a 100.15344 puntos del inicio del fondo.

El CSS ajusta el fondo completo a la altura de la sección para conservar el paisaje detrás de «Formal», aunque el texto web ocupe más líneas que en el PDF. Una máscara de 40 px únicamente en el borde superior une las rayas con los 43 px de solapamiento de Ceremonia. El resto del paisaje conserva su opacidad, sin filtros ni mezcla de color. La tarjeta se representa por separado con alfa 72 %.
