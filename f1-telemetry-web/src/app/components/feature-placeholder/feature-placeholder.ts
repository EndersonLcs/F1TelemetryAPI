import { Component, inject } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';

export interface PlaceholderRouteData {
  title: string;
  phase: string;
  description: string;
  highlights: string[];
}

@Component({
  selector: 'app-feature-placeholder',
  standalone: true,
  imports: [RouterLink],
  templateUrl: './feature-placeholder.html',
  styleUrl: './feature-placeholder.scss',
})
export class FeaturePlaceholderComponent {
  private readonly route = inject(ActivatedRoute);
  readonly data = this.route.snapshot.data as PlaceholderRouteData;
}
