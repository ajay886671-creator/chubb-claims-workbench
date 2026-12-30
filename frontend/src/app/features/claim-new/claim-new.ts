import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { ApiService } from '../../core/api.service';
import {
  ClaimType,
  CreateClaimRequest,
  Lookups,
  Market,
  ClaimPriority,
} from '../../core/models';

@Component({
  selector: 'app-claim-new',
  imports: [FormsModule, RouterLink],
  templateUrl: './claim-new.html',
  styleUrl: './claim-new.css',
})
export class ClaimNewComponent implements OnInit {
  private readonly api = inject(ApiService);
  private readonly router = inject(Router);

  readonly lookups = signal<Lookups | null>(null);
  readonly submitting = signal(false);
  readonly error = signal<string | null>(null);

  readonly marketCurrency: Record<Market, string> = {
    UnitedKingdom: 'GBP',
    UnitedStates: 'USD',
    Canada: 'CAD',
    Australia: 'AUD',
    Germany: 'EUR',
    Singapore: 'SGD',
  };

  model = {
    claimType: 'Motor' as ClaimType,
    priority: 'Medium' as ClaimPriority,
    description: '',
    lossDate: '',
    claimAmount: null as number | null,
    reserveAmount: null as number | null,
    market: 'UnitedKingdom' as Market,
    assignedAdjusterId: null as number | null,
    // claimant
    claimantName: '',
    claimantEmail: '',
    claimantPhone: '',
    claimantAddress: '',
    claimantCity: '',
    claimantPostalCode: '',
    claimantCountry: 'United Kingdom',
    // policy
    policyNumber: '',
    coverageLimit: null as number | null,
    premium: null as number | null,
    policyStart: '',
    policyEnd: '',
  };

  ngOnInit(): void {
    this.api.getLookups().subscribe((l) => {
      this.lookups.set(l);
      if (l.adjusters.length > 0 && !this.model.assignedAdjusterId) {
        this.model.assignedAdjusterId = l.adjusters[0].id;
      }
    });
  }

  currency(): string {
    return this.marketCurrency[this.model.market] ?? 'GBP';
  }

  submit(): void {
    if (!this.isValid()) {
      this.error.set('Please complete all required fields.');
      return;
    }

    const req: CreateClaimRequest = {
      claimType: this.model.claimType,
      priority: this.model.priority,
      description: this.model.description,
      lossDate: new Date(this.model.lossDate).toISOString(),
      claimAmount: this.model.claimAmount!,
      reserveAmount: this.model.reserveAmount,
      currency: this.currency(),
      market: this.model.market,
      assignedAdjusterId: this.model.assignedAdjusterId!,
      claimant: {
        fullName: this.model.claimantName,
        email: this.model.claimantEmail,
        phone: this.model.claimantPhone || undefined,
        address: this.model.claimantAddress || undefined,
        city: this.model.claimantCity || undefined,
        postalCode: this.model.claimantPostalCode || undefined,
        country: this.model.claimantCountry,
      },
      policy: {
        policyNumber: this.model.policyNumber,
        policyType: this.model.claimType,
        market: this.model.market,
        coverageLimit: this.model.coverageLimit!,
        premium: this.model.premium ?? 0,
        startDate: new Date(this.model.policyStart).toISOString(),
        endDate: new Date(this.model.policyEnd).toISOString(),
      },
    };

    this.submitting.set(true);
    this.error.set(null);
    this.api.createClaim(req).subscribe({
      next: (claim) => this.router.navigate(['/claims', claim.id]),
      error: (e) => {
        this.error.set(e?.error?.error ?? 'Failed to create claim.');
        this.submitting.set(false);
      },
    });
  }

  private isValid(): boolean {
    const m = this.model;
    return !!(
      m.description.trim() &&
      m.lossDate &&
      m.claimAmount !== null &&
      m.market &&
      m.assignedAdjusterId &&
      m.claimantName.trim() &&
      m.claimantEmail.trim() &&
      m.claimantCountry.trim() &&
      m.policyNumber.trim() &&
      m.coverageLimit !== null &&
      m.policyStart &&
      m.policyEnd
    );
  }
}
