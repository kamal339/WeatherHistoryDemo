import { HttpClientTestingModule, HttpTestingController } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { App } from './app';

describe('App', () => {
  let component: App;
  let fixture: ComponentFixture<App>;
  let httpMock: HttpTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      declarations: [App],
      imports: [HttpClientTestingModule]
    }).compileComponents();
  });

  beforeEach(() => {
    fixture = TestBed.createComponent(App);
    component = fixture.componentInstance;
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should create the app', () => {
    expect(component).toBeTruthy();
  });

  it('should retrieve weather entries from the server', () => {
    const mockWeather = [
      { date: '2021-02-27', minTemperature: 2, maxTemperature: 12, precipitation: 1, status: 'ok', errorMessage: null, source: 'cache' }
    ];

    component.ngOnInit();

    const req = httpMock.expectOne('/api/weather');
    expect(req.request.method).toEqual('GET');
    req.flush(mockWeather);

    expect(component.loading()).toBe(false);
    expect(component.weather()).toEqual(mockWeather);
  });

  it('should sort entries by date and show row details', () => {
    const older = { date: '2020-07-13', minTemperature: 27, maxTemperature: 38, precipitation: 0, status: 'ok' as const, errorMessage: null, source: 'cache' };
    const newer = { date: '2022-06-02', minTemperature: 20, maxTemperature: 28, precipitation: 12, status: 'ok' as const, errorMessage: null, source: 'cache' };

    component.weather.set([newer, older]);
    component.toggleSort();

    expect(component.ascending()).toBe(true);
    expect(component.weather()).toEqual([older, newer]);

    component.selectEntry(older);
    expect(component.selected()).toBe(older);
  });

  it('should show a clear error when the API request fails', () => {
    component.ngOnInit();

    const req = httpMock.expectOne('/api/weather');
    req.flush('failure', { status: 500, statusText: 'Server Error' });

    expect(component.loading()).toBe(false);
    expect(component.errorMessage()).toContain('Could not load weather data');
  });
});
