/**
 * Checks an uploaded avatar photo and removes the data hidden inside it.
 *
 * The API never decodes or resizes images: each app shrinks the photo to a
 * small square before uploading (see README "Avatars"). Here the API only
 * reads the file's structure: the format must match the Content-Type, the
 * size and dimensions must be within limits, and it must be a still image.
 * Metadata that can identify a person or place (EXIF, including GPS
 * location, XMP, IPTC, text comments, timestamps) is removed, so the stored
 * copy never carries it even if an app forgot to strip it.
 */

export const AVATAR_TYPES = ['image/webp', 'image/jpeg', 'image/png'] as const;
export type AvatarType = (typeof AVATAR_TYPES)[number];

/** Largest upload accepted. A 256×256 WebP or JPEG at quality 0.5 is a few KB. */
export const AVATAR_MAX_BYTES = 128 * 1024;
/** Photos are square, between these sizes in pixels. Apps upload 256×256. */
export const AVATAR_MIN_SIDE = 64;
export const AVATAR_MAX_SIDE = 512;

export class AvatarImageError extends Error {
	constructor(
		public readonly status: 400 | 413 | 415,
		public readonly code: 'invalid_image' | 'image_too_large' | 'unsupported_image_type',
		message: string,
	) {
		super(message);
		this.name = 'AvatarImageError';
	}
}

export interface CheckedAvatar {
	contentType: AvatarType;
	width: number;
	height: number;
	/** The image with its metadata removed. */
	bytes: Uint8Array;
}

const invalid = (message: string) => new AvatarImageError(400, 'invalid_image', message);

export function isAvatarType(value: string): value is AvatarType {
	return (AVATAR_TYPES as readonly string[]).includes(value);
}

/** The media type of a Content-Type header, without parameters, lowercased. */
export function mediaType(header: string | null): string {
	return (header ?? '').split(';')[0].trim().toLowerCase();
}

/** The format the bytes are actually in, from their signature, or null. */
export function sniffAvatarType(bytes: Uint8Array): AvatarType | null {
	if (bytes.length >= 3 && bytes[0] === 0xff && bytes[1] === 0xd8 && bytes[2] === 0xff) return 'image/jpeg';
	if (bytes.length >= 8 && PNG_SIGNATURE.every((b, i) => bytes[i] === b)) return 'image/png';
	if (bytes.length >= 12 && ascii(bytes, 0, 4) === 'RIFF' && ascii(bytes, 8, 4) === 'WEBP')
		return 'image/webp';
	return null;
}

export function checkAvatarImage(bytes: Uint8Array, declaredType: string): CheckedAvatar {
	if (!isAvatarType(declaredType)) {
		throw new AvatarImageError(415, 'unsupported_image_type', 'Upload a WebP, JPEG or PNG image.');
	}
	if (bytes.length > AVATAR_MAX_BYTES) {
		throw new AvatarImageError(
			413,
			'image_too_large',
			`The image is larger than ${AVATAR_MAX_BYTES / 1024} KB. Shrink it to 256×256 before uploading.`,
		);
	}
	const actual = sniffAvatarType(bytes);
	if (actual !== declaredType) {
		throw invalid(`The file isn't a ${declaredType.slice(6).toUpperCase()} image.`);
	}

	const parsed =
		actual === 'image/jpeg' ? cleanJpeg(bytes) : actual === 'image/png' ? cleanPng(bytes) : cleanWebp(bytes);

	const { width, height } = parsed;
	if (width !== height) throw invalid('The image must be square.');
	if (width < AVATAR_MIN_SIDE || width > AVATAR_MAX_SIDE) {
		throw invalid(`The image must be between ${AVATAR_MIN_SIDE} and ${AVATAR_MAX_SIDE} pixels wide.`);
	}
	return { contentType: actual, width, height, bytes: parsed.bytes };
}

/* --- Byte helpers --------------------------------------------------------- */

const PNG_SIGNATURE = [0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a];

function ascii(bytes: Uint8Array, at: number, length: number): string {
	let out = '';
	for (let i = at; i < at + length && i < bytes.length; i++) out += String.fromCharCode(bytes[i]);
	return out;
}

function u16be(bytes: Uint8Array, at: number): number {
	return (bytes[at] << 8) | bytes[at + 1];
}

function u32be(bytes: Uint8Array, at: number): number {
	return ((bytes[at] << 24) | (bytes[at + 1] << 16) | (bytes[at + 2] << 8) | bytes[at + 3]) >>> 0;
}

function u16le(bytes: Uint8Array, at: number): number {
	return bytes[at] | (bytes[at + 1] << 8);
}

function u24le(bytes: Uint8Array, at: number): number {
	return bytes[at] | (bytes[at + 1] << 8) | (bytes[at + 2] << 16);
}

function u32le(bytes: Uint8Array, at: number): number {
	return (bytes[at] | (bytes[at + 1] << 8) | (bytes[at + 2] << 16) | (bytes[at + 3] << 24)) >>> 0;
}

function concat(parts: Uint8Array[]): Uint8Array {
	const out = new Uint8Array(parts.reduce((n, p) => n + p.length, 0));
	let at = 0;
	for (const part of parts) {
		out.set(part, at);
		at += part.length;
	}
	return out;
}

interface Parsed {
	width: number;
	height: number;
	bytes: Uint8Array;
}

/* --- JPEG ----------------------------------------------------------------- */

/**
 * Walks the segments before the image data. Keeps APP0 (JFIF), APP2 (ICC
 * colour profile) and APP14 (Adobe colour transform), which affect how the
 * image looks; drops every other APPn (APP1 is EXIF and XMP, APP13 is IPTC)
 * and comments. Everything from the start of scan on is image data and is
 * copied as it is.
 */
function cleanJpeg(bytes: Uint8Array): Parsed {
	const keep: Uint8Array[] = [bytes.subarray(0, 2)];
	let size: { width: number; height: number } | null = null;
	let at = 2;
	while (at < bytes.length) {
		if (bytes[at] !== 0xff) throw invalid('The JPEG file is damaged.');
		while (bytes[at] === 0xff && at < bytes.length) at++;
		const marker = bytes[at];
		const start = at - 1;
		at++;
		if (marker === undefined || marker === 0xd9) throw invalid('The JPEG file has no image data.');
		if (marker === 0x01 || (marker >= 0xd0 && marker <= 0xd7)) {
			keep.push(bytes.subarray(start, at));
			continue;
		}
		if (at + 2 > bytes.length) throw invalid('The JPEG file is damaged.');
		const length = u16be(bytes, at);
		const end = at + length;
		if (length < 2 || end > bytes.length) throw invalid('The JPEG file is damaged.');

		if (marker === 0xda) {
			if (!size) throw invalid('The JPEG file is damaged.');
			keep.push(bytes.subarray(start));
			return { ...size, bytes: concat(keep) };
		}
		const isFrame = marker >= 0xc0 && marker <= 0xcf && marker !== 0xc4 && marker !== 0xc8 && marker !== 0xcc;
		if (isFrame) {
			if (length < 7) throw invalid('The JPEG file is damaged.');
			size = { height: u16be(bytes, at + 3), width: u16be(bytes, at + 5) };
		}
		const isApp = marker >= 0xe0 && marker <= 0xef;
		const dropped = marker === 0xfe || (isApp && marker !== 0xe0 && marker !== 0xe2 && marker !== 0xee);
		if (!dropped) keep.push(bytes.subarray(start, end));
		at = end;
	}
	throw invalid('The JPEG file has no image data.');
}

/* --- PNG ------------------------------------------------------------------ */

/** Text, EXIF and timestamp chunks. Everything else describes the image. */
const PNG_DROPPED = new Set(['tEXt', 'zTXt', 'iTXt', 'eXIf', 'tIME']);

function cleanPng(bytes: Uint8Array): Parsed {
	const keep: Uint8Array[] = [bytes.subarray(0, 8)];
	let size: { width: number; height: number } | null = null;
	let at = 8;
	while (at + 12 <= bytes.length) {
		const length = u32be(bytes, at);
		const type = ascii(bytes, at + 4, 4);
		const end = at + 12 + length;
		if (end > bytes.length) throw invalid('The PNG file is damaged.');
		if (!size) {
			if (type !== 'IHDR' || length < 8) throw invalid('The PNG file is damaged.');
			size = { width: u32be(bytes, at + 8), height: u32be(bytes, at + 12) };
		}
		if (type === 'acTL') throw invalid('Animated images can’t be used. Upload a still image.');
		if (!PNG_DROPPED.has(type)) keep.push(bytes.subarray(at, end));
		if (type === 'IEND') return { ...size, bytes: concat(keep) };
		at = end;
	}
	throw invalid('The PNG file is damaged.');
}

/* --- WebP ----------------------------------------------------------------- */

const VP8X_ANIMATION = 0x02;
const VP8X_XMP = 0x04;
const VP8X_EXIF = 0x08;

function cleanWebp(bytes: Uint8Array): Parsed {
	const riffEnd = 8 + u32le(bytes, 4);
	if (riffEnd > bytes.length || riffEnd < 20) throw invalid('The WebP file is damaged.');
	const keep: Uint8Array[] = [];
	let size: { width: number; height: number } | null = null;
	let at = 12;
	while (at + 8 <= riffEnd) {
		const type = ascii(bytes, at, 4);
		const length = u32le(bytes, at + 4);
		const data = at + 8;
		const end = data + length + (length % 2);
		if (data + length > riffEnd) throw invalid('The WebP file is damaged.');

		if (type === 'ANIM' || type === 'ANMF') {
			throw invalid('Animated images can’t be used. Upload a still image.');
		}
		if (type === 'EXIF' || type === 'XMP ') {
			at = end;
			continue;
		}
		if (type === 'VP8X') {
			if (length < 10) throw invalid('The WebP file is damaged.');
			if (bytes[data] & VP8X_ANIMATION) throw invalid('Animated images can’t be used. Upload a still image.');
			size = { width: u24le(bytes, data + 4) + 1, height: u24le(bytes, data + 7) + 1 };
			const chunk = bytes.slice(at, Math.min(end, riffEnd));
			chunk[8] &= ~(VP8X_EXIF | VP8X_XMP);
			keep.push(chunk);
			at = end;
			continue;
		}
		if (type === 'VP8 ' && !size) {
			if (length < 10 || bytes[data + 3] !== 0x9d || bytes[data + 4] !== 0x01 || bytes[data + 5] !== 0x2a) {
				throw invalid('The WebP file is damaged.');
			}
			size = { width: u16le(bytes, data + 6) & 0x3fff, height: u16le(bytes, data + 8) & 0x3fff };
		}
		if (type === 'VP8L' && !size) {
			if (length < 5 || bytes[data] !== 0x2f) throw invalid('The WebP file is damaged.');
			const bits = u32le(bytes, data + 1);
			size = { width: (bits & 0x3fff) + 1, height: ((bits >>> 14) & 0x3fff) + 1 };
		}
		keep.push(bytes.subarray(at, Math.min(end, riffEnd)));
		at = end;
	}
	if (!size) throw invalid('The WebP file has no image data.');

	const body = concat(keep);
	const header = new Uint8Array(12);
	header.set(bytes.subarray(0, 12));
	const riffSize = 4 + body.length;
	header[4] = riffSize & 0xff;
	header[5] = (riffSize >>> 8) & 0xff;
	header[6] = (riffSize >>> 16) & 0xff;
	header[7] = (riffSize >>> 24) & 0xff;
	return { ...size, bytes: concat([header, body]) };
}
