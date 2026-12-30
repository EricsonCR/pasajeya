import { Component, computed, inject, OnDestroy, OnInit, signal } from '@angular/core';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { BoletoService } from '../../services/boleto.service';
import { DetalleBoleto } from '../../models/detalle-boleto';
import { CurrencyPipe, DatePipe } from '@angular/common';
import { environment } from '../../../environments/environment';
import { PagarBoletoRequest } from '../../models/pagar-boleto-request';
import { firstValueFrom } from 'rxjs';
import { Pago } from '../../models/pago';

declare const MercadoPago: any;

@Component({
  imports: [DatePipe, CurrencyPipe, RouterLink],
  selector: 'app-pagar-reserva',
  styleUrl: './pagar-reserva.scss',
  templateUrl: './pagar-reserva.html',
})
export class PagarReserva implements OnInit, OnDestroy {
  private router = inject(Router);
  private route = inject(ActivatedRoute);
  private boletoService = inject(BoletoService);
  protected detalle = signal<DetalleBoleto | null>(null);
  protected error = signal<string | null>(null);
  protected modalAbierto = signal<boolean>(false);
  private brick: any;
  private claveIdempotencia = '';
  protected pago = signal<Pago | null>(null);
  protected errorPago = signal<string | null>(null);
  protected puedePagar = signal<boolean>(true);
  protected renovando = signal<boolean>(false);
  protected segundosRestantes = signal<number | null>(null);
  protected tiempoRestante = computed(() => {
    const s = this.segundosRestantes();
    if (s === null) return null;
    const min = String(Math.floor(s / 60)).padStart(2, '0');
    const seg = String(s % 60).padStart(2, '0');
    return `${min}:${seg}`;
  });
  protected vencida = computed(() => {
    const estado = this.detalle()?.estado;
    return estado === 'Anulado' || (estado === 'Reservado' && this.segundosRestantes() === 0);
  });
  private timer?: ReturnType<typeof setInterval>;

  ngOnInit(): void {
    this.route.paramMap.subscribe((params) => {
      this.cargarBoleto(params.get('codigo')!);
    });
  }

  abrirModal() {
    this.modalAbierto.set(true);
    this.claveIdempotencia = crypto.randomUUID();
    setTimeout(() => this.crearBrick());
    this.errorPago.set(null);
  }

  cerrarModal() {
    this.brick?.unmount();
    this.modalAbierto.set(false);
  }

  async renovar(codigo: string) {
    this.renovando.set(true);
    try {
      const boleto = await firstValueFrom(this.boletoService.renovar(codigo));
      await this.router.navigate(['/boletos', boleto.codigo, 'pago']);
    } catch (err: any) {
      this.errorPago.set(
        err.error?.errors?.viajeId?.[0] ??
          err.error?.detail ??
          'No se pudo renovar, intenta otra vez',
      );
    } finally {
      this.renovando.set(false);
    }
  }

  private cargarBoleto(codigo: string) {
    this.puedePagar.set(true);
    this.errorPago.set(null);
    clearInterval(this.timer);
    this.segundosRestantes.set(null);
    this.boletoService.obtener(codigo).subscribe({
      next: (data) => {
        this.detalle.set(data);
        if (data.estado === 'Reservado' && data.reservadoHasta) {
          const hasta = data.reservadoHasta;
          this.actualizarContador(hasta);
          this.timer = setInterval(() => {
            this.actualizarContador(hasta);
          }, 1000);
        }
      },
      error: () => {
        this.error.set('La reserva no existe');
      },
    });
  }

  private async crearBrick() {
    const mp = new MercadoPago(environment.mercadoPagoPublicKey, { locale: 'es-PE' });
    this.brick = await mp.bricks().create('cardPayment', 'cardPaymentBrick_container', {
      initialization: { amount: this.detalle()!.precio },
      customization: {
        paymentMethods: {
          types: { excluded: ['debit_card'] },
        },
        visual: {
          texts: { formTitle: 'Tarjeta de crédito' },
          style: {
            customVariables: { baseColor: '#2f5799', baseColorSecondVariant: '#6f9bd8' },
          },
        },
      },
      callbacks: {
        onReady: () => {},
        onSubmit: (formData: any) => this.enviarPago(formData),
        onError: (error: any) => console.error(error),
      },
    });
  }

  private async enviarPago(formData: any): Promise<void> {
    const request: PagarBoletoRequest = {
      token: formData.token,
      medioPago: formData.payment_method_id,
      cuotas: formData.installments,
      correoPagador: formData.payer.email,
      claveIdempotencia: this.claveIdempotencia,
    };
    try {
      const pago = await firstValueFrom(this.boletoService.pagar(this.detalle()!.codigo, request));
      this.pago.set(pago);
      clearInterval(this.timer);
      this.segundosRestantes.set(null);
    } catch (err: any) {
      if (err.status === 409) {
        this.puedePagar.set(false);
        try {
          const detalle = await firstValueFrom(this.boletoService.obtener(this.detalle()!.codigo));
          this.detalle.set(detalle);
          if (detalle.estado === 'Pagado') {
            clearInterval(this.timer);
            this.segundosRestantes.set(null);
          } else if (detalle.estado === 'Reservado') {
            this.errorPago.set(
              err.error?.detail ?? 'No se pudo procesar el pago, intenta otra vez',
            );
            this.puedePagar.set(true);
          }
        } catch {
          this.errorPago.set('No pudimos actualizar tu boleto. Recarga la página.');
        }
      } else {
        this.errorPago.set(err.error?.detail ?? 'No se pudo procesar el pago, intenta otra vez');
      }
    }
    this.cerrarModal();
  }

  ngOnDestroy(): void {
    this.brick?.unmount();
    clearInterval(this.timer);
  }

  private actualizarContador(hasta: string) {
    const horaVencimiento = new Date(hasta).getTime();
    const horaActual = Date.now();
    const segRes = (horaVencimiento - horaActual) / 1000;
    const redondeo = Math.floor(segRes);
    this.segundosRestantes.set(Math.max(0, redondeo));
    if (redondeo <= 0) {
      clearInterval(this.timer);
      this.cerrarModal();
      this.errorPago.set(null);
    }
  }
}
