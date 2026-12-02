import { Component, OnDestroy, OnInit, computed, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { ApiService, ImportJob, Paged } from './api.service';

const PAGE_SIZE = 10;

@Component({
  selector: 'app-imports',
  imports: [DatePipe, RouterLink],
  template: `
    <section class="card">
      <h2>CSV Yükle</h2>
      <input #f type="file" accept=".csv" />
      <button (click)="upload(f)" [disabled]="uploading()">Yükle</button>
      @if (message()) {
        <p class="msg">{{ message() }}</p>
      }
    </section>

    <section class="card">
      <h2>Yüklenen Dosyalar</h2>
      @if (data(); as d) {
        @if (d.items.length === 0) {
          <p>Henüz dosya yüklenmedi.</p>
        } @else {
          <table>
            <thead>
              <tr>
                <th>Dosya</th>
                <th>Yüklenme</th>
                <th>Durum</th>
                <th>İlerleme</th>
                <th>Toplam</th>
                <th>Başarılı</th>
                <th>Hatalı</th>
                <th>Mükerrer</th>
              </tr>
            </thead>
            <tbody>
              @for (j of d.items; track j.id) {
                <tr>
                  <td><a [routerLink]="['/imports', j.id]">{{ j.fileName }}</a></td>
                  <td>{{ j.uploadedAt | date: 'dd.MM.yyyy HH:mm:ss' }}</td>
                  <td><span [class]="'badge ' + j.status">{{ j.status }}</span></td>
                  <td>
                    <progress [value]="j.progressPercent" max="100"></progress>
                    {{ j.progressPercent }}%
                  </td>
                  <td>{{ j.totalRecords }}</td>
                  <td>{{ j.successCount }}</td>
                  <td>{{ j.errorCount }}</td>
                  <td>{{ j.duplicateCount }}</td>
                </tr>
              }
            </tbody>
          </table>
          <div class="pager">
            <button (click)="go(page() - 1)" [disabled]="page() <= 1">Önceki</button>
            <span>{{ page() }} / {{ totalPages() }}</span>
            <button (click)="go(page() + 1)" [disabled]="page() >= totalPages()">Sonraki</button>
          </div>
        }
      } @else {
        <p>Yükleniyor...</p>
      }
    </section>
  `,
})
export class ImportsPage implements OnInit, OnDestroy {
  private api = inject(ApiService);
  private timer?: ReturnType<typeof setInterval>;

  data = signal<Paged<ImportJob> | null>(null);
  page = signal(1);
  message = signal('');
  uploading = signal(false);
  totalPages = computed(() => Math.max(1, Math.ceil((this.data()?.totalCount ?? 0) / PAGE_SIZE)));

  ngOnInit() {
    this.load();
    // devam eden işlemlerin ilerlemesi görünsün diye 3 sn'de bir yenile
    this.timer = setInterval(() => this.load(), 3000);
  }

  ngOnDestroy() {
    clearInterval(this.timer);
  }

  load() {
    this.api.list(this.page(), PAGE_SIZE).subscribe({
      next: (d) => {
        this.data.set(d);
        if (this.message().startsWith('API\'ye ulaşılamıyor')) {
          this.message.set('');
        }
      },
      error: () => this.message.set('API\'ye ulaşılamıyor. API 5000 portunda çalışıyor mu?'),
    });
  }

  go(page: number) {
    this.page.set(page);
    this.load();
  }

  upload(input: HTMLInputElement) {
    const file = input.files?.[0];
    if (!file) {
      this.message.set('Önce bir dosya seç.');
      return;
    }

    this.uploading.set(true);
    this.api.upload(file).subscribe({
      next: () => {
        this.message.set('Dosya yüklendi, arka planda işleniyor.');
        input.value = '';
        this.uploading.set(false);
        this.go(1);
      },
      error: (e) => {
        this.message.set(e.error?.detail ?? e.error?.title ?? 'Yükleme başarısız.');
        this.uploading.set(false);
      },
    });
  }
}