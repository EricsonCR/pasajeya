export interface DetalleBoleto {
  id: number;
  viajeId: number;
  estado: string;
  origen: string;
  destino: string;
  salida: string;
  numeroAsiento: number;
  precio: number;
  nombres: string;
  apellidos: string;
  dni: string;
  reservadoHasta: string | null;
  numeroOperacion: string | null;
  fechaPago: string | null;
}
