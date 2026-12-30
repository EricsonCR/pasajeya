# Producto – PasajeYa

## Visión
Que comprar un pasaje de bus en línea sea rápido y confiable para el pasajero,
y que la empresa de buses administre su operación desde un solo lugar.

## Usuarios
| Usuario | Qué hace |
|---|---|
| **Pasajero** | Busca viajes, elige y reserva su asiento, paga y recibe su boleto. Puede tener una cuenta para ver sus datos y compras. |
| **Administrador** | Gestiona ciudades, rutas, buses y viajes, y revisa los boletos vendidos y reservados. |

## Alcance
- Los pagos usan una pasarela en modo de pruebas: se simulan con tarjeta de crédito
  de prueba, sin dinero real. Yape queda para más adelante.
- La analítica de ventas y la predicción de demanda quedan para una etapa posterior.

## Reglas de negocio

**Búsqueda**
- Origen y destino deben ser ciudades existentes y distintas.
- La fecha va desde hoy hasta 30 días después.
- Si la fecha es hoy, solo se muestran los viajes que aún no salen.
- Los resultados se ordenan por hora de salida.
- Un viaje sin asientos disponibles se muestra como agotado y no permite elegir asiento.

**Asientos**
- Un asiento está ocupado si tiene un boleto pagado o una reserva vigente.
- Asientos disponibles = capacidad del bus − asientos ocupados.

**Reserva**
- Datos obligatorios: DNI (8 dígitos), nombres, apellidos y correo. Celular opcional (9 dígitos).
- Se reserva un asiento a la vez.
- La reserva bloquea el asiento por 15 minutos para pagar.
- Si la reserva vence sin pago, el asiento vuelve a estar libre.
- Un asiento no puede tener dos reservas vigentes: si otro pasajero lo tomó primero, se avisa y se debe elegir otro.
- Solo se puede reservar en viajes que aún no salen (a la hora de salida ya no se puede).
- Una reserva vencida se puede renovar con los mismos datos si el asiento sigue libre y el viaje aún no sale: se crea una reserva nueva de 15 minutos y la vencida queda anulada.

**Pago**
- Se paga solo con tarjeta de crédito.
- El monto es el precio del viaje.
- Solo se puede pagar una reserva vigente.
- Un boleto pagado no se puede volver a pagar.
- Si el pago es rechazado, el boleto sigue reservado y se puede reintentar mientras la reserva siga vigente.
- Repetir la misma clave de idempotencia no cobra dos veces.
- El comprobante solo existe para boletos pagados.

## Historias de usuario
Detalle en GitHub Issues.

| Épica | HU | Issue |
|---|---|---|
| E1 Búsqueda (#1) | HU-01 Buscar viajes por origen, destino y fecha | #2 |
| E2 Compra (#6) | HU-02 Ver asientos de un viaje y elegir uno | #7 |
| E2 Compra (#6) | HU-03 Reservar un asiento | #9 |
| E2 Compra (#6) | HU-04 Pagar con tarjeta | #17 |
| E2 Compra (#6) | HU-05 Ver comprobante de pago | #18 |
| E2 Compra (#6) | HU-06 Manejar pagos fallidos | #19 |
| E2 Compra (#6) | HU-07 Ver el tiempo restante de mi reserva | #31 |
| Sin épica | HU-08 Renovar mi reserva vencida | #42 |
| Sin épica | HU-09 Estilo de página | #52 |
| Sin épica | HU-10 Header y footer | #53 |
| Sin épica | HU-11 Rediseño de la búsqueda | #54 |
