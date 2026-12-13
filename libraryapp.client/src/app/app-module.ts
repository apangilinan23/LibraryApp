import { HttpClientModule } from '@angular/common/http';
import { NgModule, provideBrowserGlobalErrorListeners } from '@angular/core';
import { BrowserModule } from '@angular/platform-browser';
import { ReactiveFormsModule } from '@angular/forms';

import { AppRoutingModule } from './app-routing-module';
import { App } from './app';
import { BooksPage } from './components/books/books-page';
import { BorrowersPage } from './components/borrowers/borrowers-page';
import { LoansPage } from './components/loans/loans-page';
import { InsightsPage } from './components/insights/insights-page';

@NgModule({
  declarations: [
    App, BooksPage, BorrowersPage, LoansPage, InsightsPage
  ],
  imports: [
    BrowserModule, HttpClientModule, ReactiveFormsModule,
    AppRoutingModule
  ],
  providers: [
    provideBrowserGlobalErrorListeners()
  ],
  bootstrap: [App]
})
export class AppModule { }
