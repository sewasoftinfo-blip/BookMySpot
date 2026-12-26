import { Component, OnInit, inject, signal } from '@angular/core';
import { CurrencyPipe, DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { HttpErrorResponse } from '@angular/common/http';
import { Booking, BookingService, Spot } from './booking.service';

@Component({
  selector: 'app-root',
  imports: [FormsModule, CurrencyPipe, DatePipe],
  templateUrl: './app.component.html',
  styleUrl: './app.component.css',
})
export class AppComponent implements OnInit {
  private api = inject(BookingService);

  spots = signal<Spot[]>([]);
  bookings = signal<Booking[]>([]);
  selected = signal<Spot | null>(null);
  apiHost = signal<string | null>(null);
  message = signal<{ kind: 'ok' | 'error'; text: string } | null>(null);
  printing = signal<number | null>(null);
  saving = signal(false);

  form = { customerName: '', email: '', date: this.tomorrow() };

  ngOnInit() {
    this.api.health().subscribe({
      next: (h) => this.apiHost.set(h.host),
      error: () => this.apiHost.set(null),
    });
    this.api.spots().subscribe({
      next: (s) => this.spots.set(s),
      error: (e) => this.showError(e, 'Could not reach the API.'),
    });
    this.loadBookings();
  }

  select(spot: Spot) {
    this.selected.set(spot);
    this.message.set(null);
  }

  book() {
    const spot = this.selected();
    if (!spot) return;
    this.saving.set(true);
    this.api.book({ spotId: spot.id, ...this.form }).subscribe({
      next: (b) => {
        this.saving.set(false);
        this.message.set({ kind: 'ok', text: `Booked! Your code is ${b.code}.` });
        this.selected.set(null);
        this.loadBookings();
      },
      error: (e) => {
        this.saving.set(false);
        this.showError(e, 'Booking failed.');
      },
    });
  }

  printTicket(b: Booking) {
    this.printing.set(b.id);
    this.message.set(null);
    this.api.ticket(b.id).subscribe({
      next: (blob) => {
        this.printing.set(null);
        window.open(URL.createObjectURL(blob), '_blank');
      },
      error: async (e: HttpErrorResponse) => {
        this.printing.set(null);
        let text = 'Ticket printing failed.';
        if (e.error instanceof Blob) {
          try {
            const problem = JSON.parse(await e.error.text());
            text = `${problem.title ?? 'Error'}: ${problem.detail ?? ''}`;
          } catch {}
        }
        this.message.set({ kind: 'error', text });
      },
    });
  }

  private loadBookings() {
    this.api.bookings().subscribe({ next: (b) => this.bookings.set(b) });
  }

  private showError(e: HttpErrorResponse, fallback: string) {
    const text = e.error?.error ?? e.error?.detail ?? fallback;
    this.message.set({ kind: 'error', text });
  }

  private tomorrow() {
    const d = new Date();
    d.setDate(d.getDate() + 1);
    return d.toISOString().slice(0, 10);
  }
}
