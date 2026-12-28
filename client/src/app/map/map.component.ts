import { Component, inject } from '@angular/core';
import { map } from 'rxjs';
import { Station, TasksService } from '../services/tasks.service';
import { allTags } from '../tags';

// Only decoration: every line has its name next to it, and there are too many to tell apart by colour alone
const colours = ['#2340c8', '#c01f37', '#0b7a48', '#b35c00', '#7a2fb8', '#00738a', '#b0207a', '#5c6b00', '#8a4b2a', '#3d5a80', '#006b5e', '#6b4fc9', '#595f83'];
export const lineColour = (tag: string) => colours[(allTags.indexOf(tag) + colours.length) % colours.length];

/** Topics as railway lines, tasks as their stations, from the easiest. */
@Component({
    selector: 'app-map',
    templateUrl: './map.component.html',
    styleUrls: ['./map.component.scss'],
    standalone: false
})
export class MapComponent {
  colour = lineColour;
  lines$ = inject(TasksService).getMap().pipe(map(stations => linesOf(stations)));
}

export function linesOf(stations: Station[]) {
  return [...allTags, 'other'].map(tag => {
    const own = stations.filter(station => tag == 'other' ? !station.tags.length : station.tags.includes(tag));
    return { tag, stations: own, solved: own.filter(station => station.solved).length, next: own.find(station => !station.solved) };
  }).filter(line => line.stations.length);
}
