import { Component, Input, OnChanges } from '@angular/core';
import { RatingChange } from 'src/app/models/member';
import { rankKey } from 'src/app/ranks';

const width = 1000, height = 200, edge = 12;

/** Rank, rating and how it changed from one competition to the next. */
@Component({
    selector: 'app-rating',
    templateUrl: './rating.component.html',
    standalone: false
})
export class RatingComponent implements OnChanges {
  @Input({ required: true }) ratings: RatingChange[];
  rank = '';
  latest: RatingChange;
  newestFirst: RatingChange[] = [];
  points: { x: number, y: number, rating: RatingChange }[] = [];
  line = '';
  low = 0;
  high = 0;
  viewBox = `0 0 ${width} ${height}`;

  ngOnChanges(): void {
    this.latest = this.ratings.at(-1);
    this.rank = rankKey(this.latest?.rating ?? null);
    this.newestFirst = [...this.ratings].reverse();
    const values = this.ratings.map(rating => rating.rating);
    this.low = Math.floor((Math.min(...values) - 20) / 50) * 50;
    this.high = Math.ceil((Math.max(...values) + 20) / 50) * 50;
    this.points = this.ratings.map((rating, i) => ({
      rating,
      x: edge + (width - 2 * edge) * i / Math.max(1, this.ratings.length - 1),
      y: height - height * (rating.rating - this.low) / (this.high - this.low)
    }));
    this.line = this.points.map(point => `${point.x},${point.y}`).join(' ');
  }
}
