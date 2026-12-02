
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { vi } from 'vitest';

import { Dashboard } from './dashboard';
import { CourseService } from '../../admin/courses/course.service';
import { EnrollmentService } from '../../enrollments/enrollment.service';

describe('Dashboard', () => {
  let component: Dashboard;
  let fixture: ComponentFixture<Dashboard>;

  // Mock CourseService
  const mockCourseService = {
    getCourses: vi.fn().mockReturnValue(
      of({
        items: [],
        pageNumber: 1,
        pageSize: 6,
        totalRecords: 0,
        totalPages: 0,
      }),
    ),
  };

  // Mock EnrollmentService
  const mockEnrollmentService = {
    getMyEnrollments: vi.fn().mockReturnValue(
      of({
        items: [],
        pageNumber: 1,
        pageSize: 6,
        totalRecords: 0,
        totalPages: 0,
      }),
    ),
  };

  beforeEach(async () => {
    vi.clearAllMocks();

    await TestBed.configureTestingModule({
      imports: [Dashboard],
      providers: [
        { provide: CourseService, useValue: mockCourseService },
        { provide: EnrollmentService, useValue: mockEnrollmentService },
        provideRouter([]),
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(Dashboard);
    component = fixture.componentInstance;
  });

  // Test 1: Component creation
  it('should create', () => {
    expect(component).toBeTruthy();
  });

  // Test 2: Initial signal values
  it('should initialize with default values', () => {
    expect(component.availableCourses()).toEqual([]);
    expect(component.recentEnrollments()).toEqual([]);

    expect(component.activeEnrollmentCount()).toBe(0);
    expect(component.cancelledEnrollmentCount()).toBe(0);
    expect(component.totalEnrollmentCount()).toBe(0);
    expect(component.availableCourseCount()).toBe(0);
    expect(component.openSeatCount()).toBe(0);

    expect(component.isLoading()).toBe(true);
    expect(component.courseError()).toBe('');
    expect(component.enrollmentError()).toBe('');
  });

  // Test 3: Service calls on initialization
  it('should call course and enrollment services on initialization', () => {
    fixture.detectChanges();

    expect(mockCourseService.getCourses).toHaveBeenCalledWith(
      1,
      6,
      { isActive: true },
    );

    expect(mockEnrollmentService.getMyEnrollments).toHaveBeenCalledWith(
      1,
      6,
    );
  });

  it('should filter out inactive courses and courses with zero available seats', () => {
  mockCourseService.getCourses.mockReturnValue(
    of({
      items: [
        { courseId: 1, courseName: 'Angular', isActive: true, availableSeats: 5 },
        { courseId: 2, courseName: 'React', isActive: false, availableSeats: 10 },
        { courseId: 3, courseName: 'Java', isActive: true, availableSeats: 0 },
      ],
      pageNumber: 1,
      pageSize: 6,
      totalRecords: 3,
      totalPages: 1,
    }),
  );

  fixture.detectChanges();

  expect(component.availableCourses()).toHaveLength(1);
  expect(component.availableCourses()[0].courseName).toBe('Angular');
});

it('should calculate the available course count correctly', () => {
  mockCourseService.getCourses.mockReturnValue(
    of({
      items: [
        { courseId: 1, courseName: 'Angular', isActive: true, availableSeats: 5 },
        { courseId: 2, courseName: 'React', isActive: true, availableSeats: 10 },
        { courseId: 3, courseName: 'Java', isActive: false, availableSeats: 8 },
      ],
      pageNumber: 1,
      pageSize: 6,
      totalRecords: 3,
      totalPages: 1,
    }),
  );

  fixture.detectChanges();

  expect(component.availableCourseCount()).toBe(2);
});


// Test 2: Should calculate total enrollment count
it('should calculate total enrollment count correctly', () => {
  mockEnrollmentService.getMyEnrollments.mockReturnValue(
    of({
      items: [],
      pageNumber: 1,
      pageSize: 6,
      totalRecords: 10,
      totalPages: 2,
    }),
  );

  fixture.detectChanges();

  expect(component.totalEnrollmentCount()).toBe(10);
});


it('should calculate active enrollment count correctly', () => {
  mockEnrollmentService.getMyEnrollments.mockImplementation(
    (_page: number, _size: number, filters?: { status: number }) =>
      of({
        items: [],
        pageNumber: 1,
        pageSize: 1,
        totalRecords: filters?.status === 0 ? 4 : 2,
        totalPages: 1,
      }),
  );

  fixture.detectChanges();

  expect(component.activeEnrollmentCount()).toBe(4);
});

it('should calculate cancelled enrollment count correctly', () => {
  mockEnrollmentService.getMyEnrollments.mockImplementation(
    (_page: number, _size: number, filters?: { status: number }) =>
      of({
        items: [],
        pageNumber: 1,
        pageSize: 1,
        totalRecords: filters?.status === 1 ? 3 : 0,
        totalPages: 1,
      }),
  );

  fixture.detectChanges();

  expect(component.cancelledEnrollmentCount()).toBe(3);
});


it('should return Active for status 0', () => {
  expect(component.statusLabel(0)).toBe('Active');
});

// Test 6: Should return Cancelled for status 1
it('should return Cancelled for status 1', () => {
  expect(component.statusLabel(1)).toBe('Cancelled');
});


it('should set loading to false after data loads', () => {
  fixture.detectChanges();

  expect(component.isLoading()).toBe(false);
});


it('should display available courses in the template', () => {
  mockCourseService.getCourses.mockReturnValue(
    of({
      items: [
        { courseId: 1, courseName: 'Angular', isActive: true, availableSeats: 5 },
      ],
      pageNumber: 1,
      pageSize: 6,
      totalRecords: 1,
      totalPages: 1,
    }),
  );

  fixture.detectChanges();

  expect(fixture.nativeElement.textContent).toContain('Angular');
});


it('should handle an empty course list', () => {
  mockCourseService.getCourses.mockReturnValue(
    of({
      items: [],
      pageNumber: 1,
      pageSize: 6,
      totalRecords: 0,
      totalPages: 0,
    }),
  );

  fixture.detectChanges();

  expect(component.availableCourses()).toEqual([]);
  expect(component.availableCourseCount()).toBe(0);
  expect(component.openSeatCount()).toBe(0);
});
});
