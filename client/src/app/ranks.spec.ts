import { rankKey } from './ranks';

describe('rankKey', () => {
  it('grows with the rating', () => {
    expect([null, 999, 1000, 1149, 1150, 1300, 1500].map(rankKey)).toEqual(
      ['Passenger', 'Passenger', 'Conductor', 'Conductor', 'Driver', 'Dispatcher', 'Stationmaster'].map(rank => 'Ranks.' + rank));
  });
});
