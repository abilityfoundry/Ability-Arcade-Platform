/*
  Avatar photo checks (src/avatarImage.ts) on real image files. Each photo
  fixture was made with a GPS location, a camera make and model, an author
  and a comment in it; none of that may survive, and the picture itself must
  come through intact.
*/
import { describe, expect, it } from 'vitest';
import { AvatarImageError, checkAvatarImage, sniffAvatarType } from '../src/avatarImage';
import { avatarFixture as fixture } from './helpers';

/** Text that only the metadata carries. */
const PRIVATE_TEXT = ['Exif', 'TestPhone', 'LocationCam', 'Test Person', 'home address', 'ns.adobe.com/xap'];

function contains(bytes: Uint8Array, text: string): boolean {
	return Buffer.from(bytes).includes(Buffer.from(text, 'latin1'));
}

function failure(run: () => unknown): AvatarImageError {
	try {
		run();
	} catch (err) {
		if (err instanceof AvatarImageError) return err;
		throw err;
	}
	throw new Error('expected an AvatarImageError');
}

describe('photos that are accepted', () => {
	const cases: [string, string, number][] = [
		['photo-256.jpg', 'image/jpeg', 256],
		['photo-128.png', 'image/png', 128],
		['photo-256.webp', 'image/webp', 256],
		['photo-256-lossless.webp', 'image/webp', 256],
	];

	for (const [name, type, side] of cases) {
		it(`${name}: reads its size and removes the location and other metadata`, () => {
			const original = fixture(name);
			expect(PRIVATE_TEXT.some((text) => contains(original, text))).toBe(true);

			const checked = checkAvatarImage(original, type);
			expect(checked).toMatchObject({ contentType: type, width: side, height: side });
			for (const text of PRIVATE_TEXT) expect(contains(checked.bytes, text)).toBe(false);
			expect(sniffAvatarType(checked.bytes)).toBe(type);
			expect(checked.bytes.length).toBeLessThan(original.length);
		});
	}

	it('JPEG: the image data after the metadata is kept byte for byte', () => {
		const original = fixture('photo-256.jpg');
		const checked = checkAvatarImage(original, 'image/jpeg');
		const scan = (bytes: Uint8Array) => Buffer.from(bytes).subarray(Buffer.from(bytes).indexOf(Buffer.from([0xff, 0xda])));
		expect(scan(checked.bytes).equals(scan(original))).toBe(true);
	});

	it('WebP: the RIFF size is corrected and the metadata flags are cleared', () => {
		const checked = checkAvatarImage(fixture('photo-256.webp'), 'image/webp');
		const view = Buffer.from(checked.bytes);
		expect(view.readUInt32LE(4) + 8).toBe(checked.bytes.length);
		expect(view.toString('latin1', 12, 16)).toBe('VP8X');
		expect(view[20] & 0x0c).toBe(0);
	});

	it('PNG: ends at IEND, and the image chunks are kept', () => {
		const checked = checkAvatarImage(fixture('photo-128.png'), 'image/png');
		const view = Buffer.from(checked.bytes);
		expect(view.toString('latin1', view.length - 8, view.length - 4)).toBe('IEND');
		expect(view.includes(Buffer.from('IDAT'))).toBe(true);
	});
});

describe('photos that are refused', () => {
	it('a type other than WebP, JPEG or PNG: 415', () => {
		const err = failure(() => checkAvatarImage(fixture('photo-256.jpg'), 'image/gif'));
		expect([err.status, err.code]).toEqual([415, 'unsupported_image_type']);
	});

	it('bytes that are not the declared type', () => {
		const err = failure(() => checkAvatarImage(fixture('photo-256.jpg'), 'image/png'));
		expect([err.status, err.code]).toEqual([400, 'invalid_image']);
		expect(failure(() => checkAvatarImage(new TextEncoder().encode('<svg></svg>'), 'image/png')).code).toBe(
			'invalid_image',
		);
	});

	it('over the size limit: 413', () => {
		const err = failure(() => checkAvatarImage(fixture('too-large.png'), 'image/png'));
		expect([err.status, err.code]).toEqual([413, 'image_too_large']);
	});

	it('not square, too small or too large in pixels', () => {
		expect(failure(() => checkAvatarImage(fixture('not-square.jpg'), 'image/jpeg')).message).toMatch(/square/);
		expect(failure(() => checkAvatarImage(fixture('too-small.png'), 'image/png')).message).toMatch(/between/);
		expect(failure(() => checkAvatarImage(fixture('too-wide.jpg'), 'image/jpeg')).message).toMatch(/between/);
	});

	it('an animated PNG', () => {
		const png = Buffer.from(fixture('photo-128.png'));
		const afterIhdr = 8 + 12 + 13;
		const actl = Buffer.from([0, 0, 0, 8, ...Buffer.from('acTL'), 0, 0, 0, 2, 0, 0, 0, 0, 0, 0, 0, 0]);
		const animated = Buffer.concat([png.subarray(0, afterIhdr), actl, png.subarray(afterIhdr)]);
		expect(failure(() => checkAvatarImage(new Uint8Array(animated), 'image/png')).message).toMatch(/Animated/);
	});

	it('an animated WebP', () => {
		const webp = Buffer.from(fixture('photo-256.webp'));
		webp[20] |= 0x02;
		expect(failure(() => checkAvatarImage(new Uint8Array(webp), 'image/webp')).message).toMatch(/Animated/);
	});

	it('damaged files', () => {
		const jpeg = fixture('photo-256.jpg');
		const beforeScan = Buffer.from(jpeg).indexOf(Buffer.from([0xff, 0xda]));
		expect(failure(() => checkAvatarImage(jpeg.subarray(0, beforeScan), 'image/jpeg')).code).toBe('invalid_image');
		const png = fixture('photo-128.png');
		expect(failure(() => checkAvatarImage(png.subarray(0, png.length - 20), 'image/png')).code).toBe(
			'invalid_image',
		);
		const webp = Buffer.from(fixture('photo-256.webp'));
		webp.writeUInt32LE(webp.length * 2, 4);
		expect(failure(() => checkAvatarImage(new Uint8Array(webp), 'image/webp')).code).toBe('invalid_image');
	});
});
