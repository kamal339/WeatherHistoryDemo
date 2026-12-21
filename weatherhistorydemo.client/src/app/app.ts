import { HttpClient } from '@angular/common/http';
import { Component, OnInit, signal } from '@angular/core';

interface WeatherEntry {
  date: string;
  minTemperature: number | null;
  maxTemperature: number | null;
  precipitation: number | null;
  status: 'ok' | 'invalid_date' | 'error' | 'timeout' | 'api_error';
  errorMessage: string | null;
  source: string | null;
}

@Component({
  selector: 'app-root',
  standalone: false,
  styleUrl: './app.css',
  templateUrl: './app.html',
})
export class App implements OnInit {
  public weather = signal<WeatherEntry[]>([]);
  public loading = signal(true);
  public errorMessage = signal<string | null>(null);
  public ascending = signal(false);
  public selected = signal<WeatherEntry | null>(null);

  constructor(private http: HttpClient) {}

  ngOnInit(): void {
    this.loadWeather();
  }

  loadWeather(): void {
    this.loading.set(true);
    this.errorMessage.set(null);

    this.http.get<WeatherEntry[]>('/api/weather').subscribe({
      next: (entries) => {
        this.weather.set(entries);
        this.loading.set(false);
      },
      error: () => {
        this.errorMessage.set('Could not load weather data. Please verify that the backend API is running.');
        this.loading.set(false);
      }
    });
  }

  toggleSort(): void {
    const nextAscending = !this.ascending();
    this.ascending.set(nextAscending);
    this.weather.update(entries =>
      [...entries].sort((left, right) => {
        const comparison = left.date.localeCompare(right.date);
        return nextAscending ? comparison : -comparison;
      })
    );
  }

  selectEntry(entry: WeatherEntry): void {
    this.selected.set(entry);
  }
}
