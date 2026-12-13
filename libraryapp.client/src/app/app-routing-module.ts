import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { BooksPage } from './components/books/books-page';
import { BorrowersPage } from './components/borrowers/borrowers-page';
import { LoansPage } from './components/loans/loans-page';
import { InsightsPage } from './components/insights/insights-page';

const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'insights' },
  { path: 'books', component: BooksPage, title: 'Books | Library' },
  { path: 'borrowers', component: BorrowersPage, title: 'Borrowers | Library' },
  { path: 'loans', component: LoansPage, title: 'Loans | Library' },
  { path: 'insights', component: InsightsPage, title: 'Insights | Library' },
  { path: '**', redirectTo: 'insights' },
];

@NgModule({
  imports: [RouterModule.forRoot(routes)],
  exports: [RouterModule]
})
export class AppRoutingModule { }
