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

    expect(component.weather()).toEqual(mockWeather);
  });
});
