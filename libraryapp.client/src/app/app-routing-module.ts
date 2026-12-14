import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { BooksPage } from './components/books/books-page';
import { BorrowersPage } from './components/borrowers/borrowers-page';
import { LoansPage } from './components/loans/loans-page';
import { InsightsPage } from './components/insights/insights-page';

const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'insights' },
  { path: 'books', component: BooksPage, title: 'Books | Shelf Esteem' },
  { path: 'borrowers', component: BorrowersPage, title: 'Borrowers | Shelf Esteem' },
  { path: 'loans', component: LoansPage, title: 'Loans | Shelf Esteem' },
  { path: 'insights', component: InsightsPage, title: 'Insights | Shelf Esteem' },
  { path: '**', redirectTo: 'insights' },
];

@NgModule({
  imports: [RouterModule.forRoot(routes)],
  exports: [RouterModule]
})
export class AppRoutingModule { }
