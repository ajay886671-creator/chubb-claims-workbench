import { DecimalPipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ApiService } from '../../core/api.service';
import { Dashboard, Market, ClaimStatus, ClaimType } from '../../core/models';

@Component({
  selector: 'app-dashboard',
  imports: [RouterLink, DecimalPipe],
  templateUrl: './dashboard.html',
  styleUrl: './dashboard.css',
})
export class DashboardComponent implements OnInit {
  private readonly api = inject(ApiService);

  readonly data = signal<Dashboard | null>(null);
  readonly error = signal<string | null>(null);

  readonly marketLabels: Record<Market, string> = {
    UnitedKingdom: 'United Kingdom',
    UnitedStates: 'United States',
    Canada: 'Canada',
    Australia: 'Australia',
    Germany: 'Germany',
    Singapore: 'Singapore',
  };

  readonly statusLabels: Record<ClaimStatus, string> = {
    Reported: 'Reported',
    UnderReview: 'Under Review',
    Investigation: 'Investigation',
    EstimatePending: 'Estimate Pending',
    Approved: 'Approved',
    PaymentIssued: 'Payment Issued',
    Closed: 'Closed',
    Rejected: 'Rejected',
    Withdrawn: 'Withdrawn',
  };

  ngOnInit(): void {
    this.api.getDashboard().subscribe({
      next: (d) => this.data.set(d),
      error: () => this.error.set('Failed to load dashboard data. Is the API running?'),
    });
  }

  money(value: number, currency = 'GBP'): string {
    return new Intl.NumberFormat('en-GB', {
      style: 'currency',
      currency,
      maximumFractionDigits: 0,
    }).format(value);
  }

  statusCount(status: ClaimStatus): number {
    return this.data()?.claimsByStatus.find((s) => s.status === status)?.count ?? 0;
  }

  maxStatusCount(): number {
    return Math.max(1, ...(this.data()?.claimsByStatus.map((s) => s.count) ?? [1]));
  }

  typeCount(type: ClaimType): number {
    return this.data()?.claimsByType.find((t) => t.claimType === type)?.count ?? 0;
  }
}
