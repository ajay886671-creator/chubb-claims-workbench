import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { ApiService } from '../../core/api.service';
import {
  Adjuster,
  ClaimListItem,
  ClaimStatus,
  ClaimType,
  Lookups,
  Market,
  PagedResult,
} from '../../core/models';

@Component({
  selector: 'app-claims',
  imports: [FormsModule, RouterLink],
  templateUrl: './claims.html',
  styleUrl: './claims.css',
})
export class ClaimsComponent implements OnInit {
  private readonly api = inject(ApiService);
  private readonly router = inject(Router);

  readonly result = signal<PagedResult<ClaimListItem> | null>(null);
  readonly lookups = signal<Lookups | null>(null);
  readonly loading = signal(false);
  readonly error = signal<string | null>(null);

  search = '';
  status = '';
  market = '';
  type = '';
  adjusterId: number | null = null;
  page = 1;
  readonly pageSize = 10;

  readonly marketLabels: Record<Market, string> = {
    Mumbai: 'Mumbai',
    Delhi: 'Delhi',
    Bengaluru: 'Bengaluru',
    Chennai: 'Chennai',
    Kolkata: 'Kolkata',
    Hyderabad: 'Hyderabad',
  };

  ngOnInit(): void {
    this.api.getLookups().subscribe((l) => this.lookups.set(l));
    this.load();
  }

  applyFilters(): void {
    this.page = 1;
    this.load();
  }

  clearFilters(): void {
    this.search = '';
    this.status = '';
    this.market = '';
    this.type = '';
    this.adjusterId = null;
    this.page = 1;
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.error.set(null);
    this.api
      .getClaims({
        search: this.search || undefined,
        status: (this.status || undefined) as ClaimStatus | undefined,
        market: (this.market || undefined) as Market | undefined,
        type: (this.type || undefined) as ClaimType | undefined,
        adjusterId: this.adjusterId ?? undefined,
        page: this.page,
        pageSize: this.pageSize,
      })
      .subscribe({
        next: (r) => {
          this.result.set(r);
          this.loading.set(false);
        },
        error: () => {
          this.error.set('Failed to load claims. Is the API running on http://localhost:5000?');
          this.loading.set(false);
        },
      });
  }

  goToPage(p: number): void {
    this.page = p;
    this.load();
  }

  openClaim(id: number): void {
    this.router.navigate(['/claims', id]);
  }

  money(value: number | null, currency: string): string {
    if (value === null) return '—';
    return new Intl.NumberFormat('en-GB', {
      style: 'currency',
      currency,
      maximumFractionDigits: 0,
    }).format(value);
  }

  totalPages(): number {
    const r = this.result();
    return r ? Math.max(1, Math.ceil(r.totalCount / r.pageSize)) : 1;
  }

  adjusters(): Adjuster[] {
    return this.lookups()?.adjusters ?? [];
  }
}
