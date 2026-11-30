import { Component, input } from '@angular/core';
import { ApiError } from '../core/api-error';

@Component({
  selector: 'app-error-alert',
  template: `
    @if (error(); as e) {
      <div class="alert" role="alert">
        <strong>{{ e.title }}</strong> {{ e.detail }}
        @if (e.errorCode || e.traceId) {
          <small>
            @if (e.errorCode) { code: {{ e.errorCode }} }
            @if (e.traceId) { · trace: {{ e.traceId }} }
          </small>
        }
      </div>
    }
  `,
})
export class ErrorAlert {
  readonly error = input<ApiError | null>(null);
}
