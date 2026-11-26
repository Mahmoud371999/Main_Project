import { Component, OnDestroy, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { catchError, forkJoin, map, of, switchMap, timer } from 'rxjs';
import { ApiError, PassportReadResponse, ReaderSettings, ReaderState } from './api.models';
import { PassportApiService, toApiError } from './passport-api.service';

interface FieldDef {
  endpoint: string;
  label: string;
}

interface FieldValue extends FieldDef {
  value: string;
}

const FIELDS: FieldDef[] = [
  { endpoint: 'surname', label: 'Surname' },
  { endpoint: 'firstname', label: 'Given names' },
  { endpoint: 'documenttype', label: 'Document type' },
  { endpoint: 'documentnumber', label: 'Document number' },
  { endpoint: 'nationality', label: 'Nationality' },
  { endpoint: 'issuer', label: 'Issuing state' },
  { endpoint: 'sex', label: 'Sex' },
  { endpoint: 'dateofbirth', label: 'Date of birth' },
  { endpoint: 'validuntil', label: 'Valid until' },
];

const ERROR_HINTS: Record<string, string> = {
  OCR_FAILED: 'The MRZ scan failed. Place the passport on the scanner and try again.',
  READER_NOT_CONNECTED: 'The contactless reader is not connected.',
  PASSPORT_NOT_DETECTED: 'No passport chip was detected. Place the passport on the reader and try again.',
  SMART_CARD_FAILED: 'Reading the chip failed. Reposition the passport and try again.',
  READER_BUSY: 'A read is already in progress.',
};

const STATE_LABELS: Record<ReaderState, string> = {
  Ready: 'Reader ready',
  Reading: 'Reading…',
  Disconnected: 'Reader disconnected',
  Error: 'Reader error',
  Unreachable: 'API unreachable',
};

const SEX_LABELS: Record<string, string> = { M: 'Male', F: 'Female', X: 'Unspecified', '<': 'Unspecified' };

const MRZ_LINE = /^[A-Z0-9<]{44}$/;

@Component({
  selector: 'app-root',
  styleUrl: './app.scss',
  templateUrl: './app.html',
})
export class App implements OnDestroy {
  private readonly api = inject(PassportApiService);

  protected readonly state = signal<ReaderState>('Unreachable');
  protected readonly stateLabel = computed(() => STATE_LABELS[this.state()]);

  protected readonly loading = signal(false);
  protected readonly error = signal<ApiError | null>(null);
  protected readonly errorText = computed(() => {
    const e = this.error();
    return e ? (ERROR_HINTS[e.code] ?? e.message) : null;
  });

  protected readonly passport = signal<PassportReadResponse | null>(null);
  protected readonly fields = signal<FieldValue[]>([]);
  protected readonly source = signal<'chip' | 'manual'>('chip');

  protected readonly manualOpen = signal(false);
  protected readonly mrz1 = signal('');
  protected readonly mrz2 = signal('');
  protected readonly line1Valid = computed(() => MRZ_LINE.test(this.mrz1()));
  protected readonly line2Valid = computed(() => MRZ_LINE.test(this.mrz2()));
  protected readonly manualValid = computed(() => this.line1Valid() && this.line2Valid());

  protected readonly fieldMap = computed(() => {
    const map: Record<string, string> = {};
    for (const f of this.fields()) {
      map[f.endpoint] = f.value;
    }
    return map;
  });
  protected readonly detailFields = computed(() =>
    this.fields()
      .filter((f) => f.endpoint !== 'surname' && f.endpoint !== 'firstname')
      .map((f) => (f.endpoint === 'sex' ? { ...f, value: SEX_LABELS[f.value] ?? f.value } : f)),
  );
  protected readonly skeletons = Array.from({ length: 8 }, (_, i) => i);

  protected readonly settingsOpen = signal(false);
  protected readonly settings = signal<ReaderSettings | null>(null);
  protected readonly settingsBusy = signal(false);
  protected readonly settingsError = signal<string | null>(null);
  protected readonly settingsSaved = signal(false);
  protected readonly pendingCom = signal('');
  protected readonly pendingReader = signal('');

  protected readonly comOptions = computed(() => this.withSaved(this.settings()?.comPorts, this.settings()?.selected.comPort));
  protected readonly readerOptions = computed(() =>
    this.withSaved(this.settings()?.smartCardReaders, this.settings()?.selected.smartCardReaderName),
  );
  protected readonly comDefaultLabel = computed(() => {
    const port = this.settings()?.defaults.comPort;
    return port ? `Default (${port})` : 'Default';
  });
  protected readonly readerDefaultLabel = computed(() => {
    const match = this.settings()?.defaults.smartCardReaderName;
    return match ? `Default (name contains “${match}”)` : 'Default (first reader found)';
  });
  protected readonly settingsDirty = computed(() => {
    const saved = this.settings()?.selected;
    return (
      !saved ||
      this.pendingCom() !== (saved.comPort ?? '') ||
      this.pendingReader() !== (saved.smartCardReaderName ?? '')
    );
  });
  protected readonly inUseCom = computed(() => {
    const s = this.settings();
    return s ? (s.selected.comPort ?? s.defaults.comPort ?? '—') : '—';
  });
  protected readonly inUseReader = computed(() => {
    const s = this.settings();
    return s ? (s.selected.smartCardReaderName ?? 'First reader found') : '—';
  });

  protected readonly photoUrl = signal<string | null>(null);
  protected readonly photoDownloadUrl = signal<string | null>(null);
  protected readonly photoMessage = signal<string | null>(null);

  private objectUrl: string | null = null;

  constructor() {
    timer(0, 4000)
      .pipe(
        switchMap(() =>
          this.api.getStatus().pipe(
            map((s) => s.state),
            catchError(() => of<ReaderState>('Unreachable')),
          ),
        ),
        takeUntilDestroyed(),
      )
      .subscribe((s) => this.state.set(s));
  }

  protected read(): void {
    if (this.loading()) {
      return;
    }

    this.start('chip');

    this.api.readPassport().subscribe({
      next: (passport) => this.succeed(passport),
      error: (err) => this.fail(err),
    });
  }

  protected toggleSettings(): void {
    const open = !this.settingsOpen();
    this.settingsOpen.set(open);

    if (open) {
      this.loadSettings();
    }
  }

  protected loadSettings(): void {
    this.settingsBusy.set(true);
    this.settingsError.set(null);
    this.settingsSaved.set(false);

    this.api.getDevices().subscribe({
      next: (settings) => this.applySettings(settings),
      error: (err) => {
        this.settingsError.set(this.describe(err));
        this.settingsBusy.set(false);
      },
    });
  }

  protected onComChange(event: Event): void {
    this.pendingCom.set((event.target as HTMLSelectElement).value);
    this.settingsSaved.set(false);
  }

  protected onReaderChange(event: Event): void {
    this.pendingReader.set((event.target as HTMLSelectElement).value);
    this.settingsSaved.set(false);
  }

  protected saveSettings(): void {
    this.settingsBusy.set(true);
    this.settingsError.set(null);
    this.settingsSaved.set(false);

    this.api
      .saveSettings({
        comPort: this.pendingCom() || null,
        smartCardReaderName: this.pendingReader() || null,
      })
      .subscribe({
        next: (settings) => {
          this.applySettings(settings);
          this.settingsSaved.set(true);
        },
        error: (err) => {
          this.settingsError.set(this.describe(err));
          this.settingsBusy.set(false);
        },
      });
  }

  private applySettings(settings: ReaderSettings): void {
    this.settings.set(settings);
    this.pendingCom.set(settings.selected.comPort ?? '');
    this.pendingReader.set(settings.selected.smartCardReaderName ?? '');
    this.settingsBusy.set(false);
  }

  private withSaved(available: string[] | undefined, saved: string | null | undefined) {
    const items = (available ?? []).map((name) => ({ name, missing: false }));

    if (saved && !items.some((i) => i.name.toLowerCase() === saved.toLowerCase())) {
      items.push({ name: saved, missing: true });
    }

    return items;
  }

  private describe(err: unknown): string {
    const e = toApiError(err);
    return ERROR_HINTS[e.code] ?? e.message;
  }

  protected toggleManual(): void {
    this.manualOpen.update((open) => !open);
  }

  protected onMrzInput(line: 1 | 2, event: Event): void {
    const input = event.target as HTMLInputElement;
    const value = input.value.toUpperCase().replace(/\s+/g, '');
    input.value = value;
    (line === 1 ? this.mrz1 : this.mrz2).set(value);
  }

  protected readManual(): void {
    if (this.loading() || !this.manualValid()) {
      return;
    }

    this.start('manual');

    this.api.readManual(this.mrz1(), this.mrz2()).subscribe({
      next: (passport) => this.succeed(passport),
      error: (err) => this.fail(err),
    });
  }

  private start(source: 'chip' | 'manual'): void {
    this.loading.set(true);
    this.error.set(null);
    this.clearResult();
    this.source.set(source);
  }

  private succeed(passport: PassportReadResponse): void {
    this.passport.set(passport);
    this.loading.set(false);
    this.loadFields();

    if (this.source() === 'chip') {
      this.loadPhoto();
    } else {
      this.photoMessage.set('Manual entry has no chip data, so there is no photo.');
    }
  }

  private fail(err: unknown): void {
    this.error.set(toApiError(err));
    this.loading.set(false);
  }

  private loadFields(): void {
    forkJoin(
      FIELDS.map((f) =>
        this.api.getField(f.endpoint).pipe(
          map((value): FieldValue => ({ ...f, value })),
          catchError(() => of<FieldValue>({ ...f, value: '—' })),
        ),
      ),
    ).subscribe((values) => this.fields.set(values));
  }

  private loadPhoto(): void {
    this.api.getPhoto().subscribe({
      next: ({ blob, contentType }) => {
        this.objectUrl = URL.createObjectURL(blob);

        if (contentType.startsWith('image/jpeg')) {
          this.photoUrl.set(this.objectUrl);
        } else {
          this.photoDownloadUrl.set(this.objectUrl);
          this.photoMessage.set(
            'The photo is stored as JPEG 2000, which browsers cannot display. You can download it instead.',
          );
        }
      },
      error: () => this.photoMessage.set('No photo is available for this passport.'),
    });
  }

  private clearResult(): void {
    this.passport.set(null);
    this.fields.set([]);
    this.photoUrl.set(null);
    this.photoDownloadUrl.set(null);
    this.photoMessage.set(null);

    if (this.objectUrl) {
      URL.revokeObjectURL(this.objectUrl);
      this.objectUrl = null;
    }
  }

  ngOnDestroy(): void {
    this.clearResult();
  }
}
