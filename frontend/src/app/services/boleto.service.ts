import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { environment } from '../../environments/environment';
import { ReservarBoletoRequest } from '../models/reservar-boleto-request';
import { Observable } from 'rxjs';
import { Boleto } from '../models/boleto';
import { DetalleBoleto } from '../models/detalle-boleto';
import { PagarBoletoRequest } from '../models/pagar-boleto-request';
import { Pago } from '../models/pago';

@Injectable({ providedIn: 'root' })
export class BoletoService {
  private http = inject(HttpClient);
  private apiUrl = environment.apiUrl;

  reservar(request: ReservarBoletoRequest): Observable<Boleto> {
    return this.http.post<Boleto>(`${this.apiUrl}/boletos`, request);
  }

  obtener(codigo: string): Observable<DetalleBoleto> {
    return this.http.get<DetalleBoleto>(`${this.apiUrl}/boletos/${codigo}`);
  }

  pagar(codigo: string, request: PagarBoletoRequest): Observable<Pago> {
    return this.http.post<Pago>(`${this.apiUrl}/boletos/${codigo}/pago`, request);
  }

  renovar(codigo: string): Observable<Boleto> {
    return this.http.post<Boleto>(`${this.apiUrl}/boletos/${codigo}/renovacion`, null);
  }
}
