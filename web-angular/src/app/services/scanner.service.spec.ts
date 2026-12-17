
import { ScannerService } from './scanner.service';

describe('ScannerService', () => {
  let scanner: ScannerService;

  beforeEach(() => {
    scanner = new ScannerService();
  });

  it('should detect four positive signals', () => {
    const result = scanner.scan(
      'Hurry! Only 2 items left in stock. A convenience fee applies. Your subscription automatically renews.'
    );

    expect(result.length).toBe(4);
  });

  it('should ignore explicitly negated signals', () => {
    const result = scanner.scan(
      'There is no countdown timer. No additional fee applies. This product is not in limited stock. The subscription does not renew automatically.'
    );

    expect(result.length).toBe(0);
  });

  it('should ignore ordinary shopping text', () => {
    const result = scanner.scan(
      'This product is available in stock. The listed price includes standard delivery.'
    );

    expect(result).toEqual([]);
  });

  it('should return no findings for empty input', () => {
    expect(scanner.scan('')).toEqual([]);
    expect(scanner.scan('   ')).toEqual([]);
  });

  it('should detect recurring billing', () => {
    const result = scanner.scan('You will be billed every month.');

    expect(result.length).toBe(1);
  });

  it('should detect urgency after a negated previous sentence', () => {
    const result = scanner.scan(
      'There is no countdown timer. Hurry, this offer ends today.'
    );

    expect(result.length).toBe(2);
    expect(result.some(item => item.evidence.toLowerCase().includes('countdown'))).toBe(false);
  });

  it('should detect multiple different signals in the same category', () => {
    const result = scanner.scan(
      'Hurry! This offer ends today. Act now!'
    );

    expect(result.length).toBe(3);
    expect(
      result.every(item => item.category === 'Urgency pressure')
    ).toBe(true);
  });

  it('should preserve repeated evidence from different sentences', () => {
    const result = scanner.scan(
      'Hurry, the offer is available. Hurry, the deal is ending.'
    );

    expect(result.length).toBe(2);
    expect(result[0].evidence.toLowerCase()).toBe('hurry');
    expect(result[1].evidence.toLowerCase()).toBe('hurry');
  });

  it('should generate traceable evidence metadata', () => {
    const result = scanner.scan('Hurry!');

    expect(result).toHaveLength(1);
    expect(result[0].ruleId).toBe('URG-001');
    expect(result[0].evidenceId).toBe('EV-URG-001-0');
    expect(result[0].sourceStart).toBe(0);
    expect(result[0].sourceEnd).toBe(5);
  });

  it('should preserve the source sentence as evidence context', () => {
  const result = scanner.scan('Hurry!');

  expect(result[0].context).toBe('Hurry');
});

  it('should generate deterministic evidence IDs for identical input', () => {
    const first = scanner.scan(
      'Hurry! Only 2 items left in stock.'
    );

    const second = scanner.scan(
      'Hurry! Only 2 items left in stock.'
    );

    expect(first.map(item => item.evidenceId)).toEqual(
      second.map(item => item.evidenceId)
    );
  });
});
