import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { Login } from './login';

describe('Login', () => {
  let component: Login;
  let fixture: ComponentFixture<Login>;
  let httpTestingController: HttpTestingController;
  let router: Router;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [Login],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    }).compileComponents();

    fixture = TestBed.createComponent(Login);
    component = fixture.componentInstance;
    httpTestingController = TestBed.inject(HttpTestingController);
    router = TestBed.inject(Router);
    vi.spyOn(router, 'navigate').mockResolvedValue(true);
    await fixture.whenStable();
  });

  afterEach(() => {
    httpTestingController.verify();
    localStorage.removeItem('enrollora_token');
    localStorage.removeItem('enrollora_role');
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('stores authentication data and redirects an Administrator after a successful login', () => {
    const credentials = {
      email: 'alex.morgan@example.com',
      password: 'SecurePass123!',
    };
    const response = {
      token: 'header.payload.signature',
      role: 'Administrator',
      name: 'Alex Morgan',
      email: credentials.email,
      expiresAt: '2026-12-01T10:00:00Z',
    };
    component.loginRequest = credentials;

    component.onLogin();

    const request = httpTestingController.expectOne((req) => req.url.endsWith('/auth/login'));
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual(credentials);

    request.flush(response);

    expect(localStorage.getItem('enrollora_token')).toBe(response.token);
    expect(localStorage.getItem('enrollora_role')).toBe(response.role);
    expect(router.navigate).toHaveBeenCalledWith(['/admin/dashboard']);
  });
});
