import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';

export interface Spot {
  id: number;
  name: string;
  location: string;
  pricePerDay: number;
}

export interface Booking {
  id: number;
  code: string;
  spotId: number;
  spotName: string;
  customerName: string;
  email: string;
  date: string;
}

export interface CreateBooking {
  spotId: number;
  customerName: string;
  email: string;
  date: string;
}

@Injectable({ providedIn: 'root' })
export class BookingService {
  private http = inject(HttpClient);

  spots() {
    return this.http.get<Spot[]>('/api/spots');
  }

  bookings() {
    return this.http.get<Booking[]>('/api/bookings');
  }

  book(req: CreateBooking) {
    return this.http.post<Booking>('/api/bookings', req);
  }

  ticket(id: number) {
    return this.http.get(`/api/bookings/${id}/ticket`, { responseType: 'blob' });
  }

  health() {
    return this.http.get<{ status: string; host: string }>('/health');
  }
}
