import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { App } from './app';

describe('App', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [App],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();
  });

  it('should create the app', () => {
    const fixture = TestBed.createComponent(App);
    expect(fixture.componentInstance).toBeTruthy();
  });

  it('should render the title and read button', async () => {
    const fixture = TestBed.createComponent(App);
    await fixture.whenStable();
    const el = fixture.nativeElement as HTMLElement;
    expect(el.querySelector('h1')?.textContent).toContain('EPassport Reader');
    expect(el.querySelector('.read-btn')?.textContent).toContain('Read passport');
  });

  it('should load the devices and show the selection when settings are opened', async () => {
    const fixture = TestBed.createComponent(App);
    const http = TestBed.inject(HttpTestingController);
    await fixture.whenStable();
    const el = fixture.nativeElement as HTMLElement;

    (el.querySelector('.icon-btn') as HTMLButtonElement).click();

    const request = http.expectOne((r) => r.url.endsWith('/api/reader/devices'));
    request.flush({
      success: true,
      error: null,
      data: {
        comPorts: ['COM4', 'COM9'],
        smartCardReaders: ['DESKO Reader 0'],
        selected: { comPort: 'COM9', smartCardReaderName: null },
        defaults: { comPort: 'COM8', smartCardReaderName: '' },
      },
    });
    await fixture.whenStable();

    const options = Array.from(el.querySelectorAll('#com-port option')).map((o) => o.textContent?.trim());
    expect(options).toEqual(['Default (COM8)', 'COM4', 'COM9']);
    expect((el.querySelector('#com-port') as HTMLSelectElement).value).toBe('COM9');
    expect(el.querySelector('.in-use')?.textContent).toContain('COM9');
  });
});
