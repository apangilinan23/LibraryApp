import { AbstractControl, ValidationErrors } from '@angular/forms';

export function nonBlank(control: AbstractControl): ValidationErrors | null {
  return typeof control.value === 'string' && control.value.trim().length > 0
    ? null
    : { nonBlank: true };
}

export function positiveInteger(control: AbstractControl): ValidationErrors | null {
  const value: unknown = control.value;
  return typeof value === 'number' && Number.isInteger(value) && value >= 1 && value <= 2147483647
    ? null
    : { positiveInteger: true };
}

export function validTimestamp(control: AbstractControl): ValidationErrors | null {
  return typeof control.value === 'string' && Number.isFinite(Date.parse(control.value))
    ? null
    : { validTimestamp: true };
}
