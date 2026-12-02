import { Component, OnDestroy, OnInit, computed, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { ApiService, ImportError, ImportJob, Paged } from './api.service';

const PAGE_SIZE = 20;

@Component({
  selector: 'app-detail',
  imports: [DatePipe, RouterLink],
  template: `
    <p><a routerLink="/">← Listeye dön</a></p>

    @if (job(); as j) {
      <section class="card">
        <h2>{{ j.fileName }} <span [class]="'badge ' + j.status">{{ j.status }}</span></h2>
        <p>
          İşlem no: {{ j.id }}<br />
          Yüklenme: {{ j.uploadedAt | date: 'dd.MM.yyyy HH:mm:ss' }}
          @if (j.startedAt) { · Başlangıç: {{ j.startedAt | date: 'HH:mm:ss' }} }
          @if (j.completedAt) { · Bitiş: {{ j.completedAt | date: 'HH:mm:ss' }} }
          @if (j.durationSeconds !== null) { · Süre: {{ j.durationSeconds.toFixed(1) }} sn }
        </p>
        <progress [value]="j.progressPercent" max="100"></progress> {{ j.progressPercent }}%
        @if (j.failureReason) {
          <p class="error-text">{{ j.failureReason }}</p>
        }
        <div class="stats">
          <div class="stat"><b>{{ j.totalRecords }}</b>Toplam</div>
          <div class="stat"><b>{{ j.processedRecords }}</b>İşlenen</div>
          <div class="stat"><b>{{ j.successCount }}</b>Başarılı</div>
          <div class="stat"><b>{{ j.errorCount }}</b>Hatalı</div>
          <div class="stat"><b>{{ j.duplicateCount }}</b>Mükerrer</div>
        </div>
      </section>

      <section class="card">
        <h2>Hatalı ve Mükerrer Kayıtlar</h2>
        <label>
          Tür:
          <select (change)="setType($any($event.target).value)">
            <option value="">Hepsi</option>
            <option value="Validation">Hatalı</option>
            <option value="Duplicate">Mükerrer</option>
          </select>
        </label>
        <a class="btn" [href]="api.exportUrl(j.id)">CSV olarak indir</a>

        @if (errors(); as e) {
          @if (e.items.length === 0) {
            <p>Kayıt yok.</p>
          } @else {
            <table>
              <thead>
                <tr><th>Satır</th><th>Tür</th><th>Açıklama</th><th>Ham veri</th></tr>
              </thead>
              <tbody>
                @for (x of e.items; track x.id) {
                  <tr>
                    <td>{{ x.rowNumber }}</td>
                    <td>{{ x.errorType }}</td>
                    <td>{{ x.errorMessage }}</td>
                    <td class="raw" [title]="x.rawData ?? ''">{{ x.rawData }}</td>
                  </tr>
                }
              </tbody>
            </table>
            <div class="pager">
              <button (click)="go(page() - 1)" [disabled]="page() <= 1">Önceki</button>
              <span>{{ page() }} / {{ totalPages() }} ({{ e.totalCount }} kayıt)</span>
              <button (click)="go(page() + 1)" [disabled]="page() >= totalPages()">Sonraki</button>
            </div>
          }
        }
      </section>
    } @else {
      <p>{{ notFound() ? 'İşlem bulunamadı.' : 'Yükleniyor...' }}</p>
    }
  `,
})
export class DetailPage implements OnInit, OnDestroy {
  api = inject(ApiService);
  private id = inject(ActivatedRoute).snapshot.paramMap.get('id')!;
  private timer?: ReturnType<typeof setInterval>;

  job = signal<ImportJob | null>(null);
  errors = signal<Paged<ImportError> | null>(null);
  notFound = signal(false);
  page = signal(1);
  type = signal('');
  totalPages = computed(() => Math.max(1, Math.ceil((this.errors()?.totalCount ?? 0) / PAGE_SIZE)));

  ngOnInit() {
    this.loadJob();
    this.loadErrors();
    // devam eden işlem varsa 2 sn'de bir yenile
    this.timer = setInterval(() => this.loadJob(), 2000);
  }

  ngOnDestroy() {
    clearInterval(this.timer);
  }

  loadJob() {
    this.api.get(this.id).subscribe({
      next: (j) => {
        const wasRunning = this.job()?.status === 'Pending' || this.job()?.status === 'Processing';
        this.job.set(j);

        const running = j.status === 'Pending' || j.status === 'Processing';
        if (running) this.loadErrors();
        else {
          clearInterval(this.timer);
          if (wasRunning) this.loadErrors();   // bitince son hali göster
        }
      },
      error: () => {
        this.notFound.set(true);
        clearInterval(this.timer);
      },
    });
  }

  loadErrors() {
    this.api.errors(this.id, this.type(), this.page(), PAGE_SIZE).subscribe((e) => this.errors.set(e));
  }

  setType(type: string) {
    this.type.set(type);
    this.go(1);
  }

  go(page: number) {
    this.page.set(page);
    this.loadErrors();
  }
}