import { Component, OnInit, inject } from '@angular/core';
import { AbstractControl, NonNullableFormBuilder, ValidationErrors, Validators } from '@angular/forms';
import { from, of } from 'rxjs';
import { map, mergeMap, switchMap, toArray } from 'rxjs/operators';

import { extractApiError } from '../../api-error';
import { BorrowerService } from '../../borrower-service';
import { toDateTimeLocalValue } from '../../date-utils';
import { InsightsService } from '../../insights-service';
import { LoansService } from '../../loans-service';
import { Loan, MostBorrowedBook, ReadingPace, TopBorrower } from '../../models';
import { validTimestamp } from '../../form-validators';

interface FastestReader {
  borrowerId: number;
  name: string;
  averagePagesPerDay: number;
  returnedLoanCount: number;
}

function dateRangeValidator(group: AbstractControl): ValidationErrors | null {
  const from = group.get('from')?.value;
  const to = group.get('to')?.value;
  return from && to && from > to ? { dateRange: true } : null;
}

@Component({
  selector: 'app-insights-page',
  templateUrl: './insights-page.html',
  standalone: false,
})
export class InsightsPage implements OnInit {
  private readonly borrowerService = inject(BorrowerService);
  private readonly insightsService = inject(InsightsService);
  private readonly loansService = inject(LoansService);
  private readonly fb = inject(NonNullableFormBuilder);
  private readonly chartColors = [
    '#234d3e',
    '#5f8c72',
    '#d0a45f',
    '#7696a2',
    '#a96f60',
    '#9c88ab',
    '#b4ad63',
    '#557080',
    '#d48c70',
    '#6c8c8a',
  ];

  topBorrowers: TopBorrower[] = [];
  topBorrowersLoading = false;
  topBorrowersError = '';
  topBorrowersLoaded = false;
  readonly readerLimits = [5, 10, 20];
  readonly topBorrowersLimit = this.fb.control(10);
  readonly topBorrowersChartType = this.fb.control<'column' | 'line'>('column');
  readonly topBorrowersForm = this.fb.group(
    {
      from: [this.defaultFromDate(), [Validators.required, validTimestamp]],
      to: [toDateTimeLocalValue(new Date()).slice(0, 10), [Validators.required, validTimestamp]],
    },
    { validators: dateRangeValidator },
  );

  fastestReaders: FastestReader[] = [];
  fastestReadersLoading = false;
  fastestReadersError = '';
  fastestReadersLoaded = false;
  readonly fastestReadersLimit = this.fb.control(10);

  get visibleFastestReaders(): FastestReader[] {
    return this.fastestReaders.slice(0, this.fastestReadersLimit.value);
  }

  borrowingPatterns: MostBorrowedBook[] = [];
  borrowingPatternsLoading = false;
  borrowingPatternsError = '';
  borrowingPatternsLoaded = false;

  ngOnInit(): void {
    this.loadTopBorrowers();
    this.loadFastestReaders();
    this.loadBorrowingPatterns();
  }

  loadTopBorrowers(): void {
    if (this.topBorrowersLoading) return;
    if (this.topBorrowersForm.invalid) {
      this.topBorrowersForm.markAllAsTouched();
      return;
    }

    const value = this.topBorrowersForm.getRawValue();
    const from = new Date(`${value.from}T00:00:00`);
    const to = new Date(`${value.to}T00:00:00`);
    to.setDate(to.getDate() + 1);
    this.topBorrowersLoading = true;
    this.topBorrowersLimit.disable();
    this.topBorrowersError = '';
    this.topBorrowers = [];
    this.topBorrowersLoaded = false;
    this.insightsService
      .getTopBorrowers(from.toISOString(), to.toISOString(), this.topBorrowersLimit.value)
      .subscribe({
        next: (result) => {
          this.topBorrowers = result;
          this.topBorrowersLoaded = true;
          this.topBorrowersLoading = false;
          this.topBorrowersLimit.enable();
        },
        error: (err) => {
          this.topBorrowersError = extractApiError(err);
          this.topBorrowersLoading = false;
          this.topBorrowersLimit.enable();
        },
      });
  }

  loadFastestReaders(): void {
    if (this.fastestReadersLoading) return;
    this.fastestReadersLoading = true;
    this.fastestReadersError = '';
    this.fastestReaders = [];
    this.fastestReadersLoaded = false;

    this.loansService
      .getLoans()
      .pipe(
        switchMap((loans) => {
          const completedLoans: Loan[] = loans.filter((loan) => loan.returnedAt !== null);
          return this.borrowerService.getBorrowers().pipe(
            switchMap((borrowers) =>
              (completedLoans.length
                ? from(completedLoans).pipe(
                    mergeMap((loan) => this.insightsService.getReadingPace(loan.id), 4),
                    toArray(),
                  )
                : of([] as ReadingPace[])
              ).pipe(
                map((paces) => ({ borrowers, paces })),
              ),
            ),
          );
        }),
      )
      .subscribe({
        next: ({ borrowers, paces }) => {
          const names = new Map(borrowers.map((borrower) => [borrower.id, borrower.name]));
          const totals = new Map<number, { pagesPerDay: number; count: number }>();
          for (const pace of paces) {
            const total = totals.get(pace.borrowerId) ?? { pagesPerDay: 0, count: 0 };
            total.pagesPerDay += pace.pagesPerDay;
            total.count += 1;
            totals.set(pace.borrowerId, total);
          }

          this.fastestReaders = Array.from(totals, ([borrowerId, total]) => ({
            borrowerId,
            name: names.get(borrowerId) ?? `Borrower #${borrowerId}`,
            averagePagesPerDay: total.pagesPerDay / total.count,
            returnedLoanCount: total.count,
          }))
            .sort(
              (left, right) =>
                right.averagePagesPerDay - left.averagePagesPerDay ||
                left.name.localeCompare(right.name),
            );
          this.fastestReadersLoaded = true;
          this.fastestReadersLoading = false;
        },
        error: (err) => {
          this.fastestReadersError = extractApiError(err);
          this.fastestReadersLoading = false;
        },
      });
  }

  loadBorrowingPatterns(): void {
    if (this.borrowingPatternsLoading) return;
    this.borrowingPatternsLoading = true;
    this.borrowingPatternsError = '';
    this.borrowingPatterns = [];
    this.borrowingPatternsLoaded = false;
    this.insightsService.getMostBorrowedBooks(10).subscribe({
      next: (result) => {
        this.borrowingPatterns = result;
        this.borrowingPatternsLoaded = true;
        this.borrowingPatternsLoading = false;
      },
      error: (err) => {
        this.borrowingPatternsError = extractApiError(err);
        this.borrowingPatternsLoading = false;
      },
    });
  }

  borrowerColumnHeight(borrowCount: number): number {
    const max = Math.max(...this.topBorrowers.map((borrower) => borrower.borrowCount), 0);
    return max > 0 ? (borrowCount / max) * 100 : 0;
  }

  get borrowerLinePoints(): { x: number; y: number }[] {
    return this.topBorrowers.map((borrower, index) => ({
      x: ((index + 0.5) / this.topBorrowers.length) * 1000,
      y: 140 - this.borrowerColumnHeight(borrower.borrowCount) * 1.35,
    }));
  }

  get borrowerLinePolyline(): string {
    return this.borrowerLinePoints.map((point) => `${point.x},${point.y}`).join(' ');
  }

  readerColumnHeight(pagesPerDay: number): number {
    const max = Math.max(...this.fastestReaders.map((reader) => reader.averagePagesPerDay), 0);
    return max > 0 ? (pagesPerDay / max) * 100 : 0;
  }

  patternColor(index: number): string {
    return this.chartColors[index % this.chartColors.length];
  }

  patternPercentage(borrowCount: number): number {
    const total = this.borrowingPatterns.reduce((sum, item) => sum + item.borrowCount, 0);
    return total > 0 ? (borrowCount / total) * 100 : 0;
  }

  get borrowingPatternsGradient(): string {
    const total = this.borrowingPatterns.reduce((sum, item) => sum + item.borrowCount, 0);
    if (total === 0) return 'conic-gradient(#e7ece8 0 100%)';

    let position = 0;
    const segments = this.borrowingPatterns.map((item, index) => {
      const start = position;
      position += (item.borrowCount / total) * 100;
      return `${this.patternColor(index)} ${start}% ${position}%`;
    });
    return `conic-gradient(${segments.join(', ')})`;
  }

  private defaultFromDate(): string {
    const from = new Date();
    from.setDate(from.getDate() - 30);
    return toDateTimeLocalValue(from).slice(0, 10);
  }
}
