import { AbstractControl, ValidationErrors } from '@angular/forms';

export function optionalHttpUrlValidator(control: AbstractControl): ValidationErrors | null {
  const value = (control.value as string | null | undefined)?.trim();
  if (!value) {
    return null;
  }

  try {
    const parsed = new URL(value);
    if (
      (parsed.protocol === 'http:' || parsed.protocol === 'https:') &&
      !parsed.username &&
      !parsed.password
    ) {
      return null;
    }
  } catch {
    // Fall through to validation error.
  }

  return { invalidUrl: true };
}
