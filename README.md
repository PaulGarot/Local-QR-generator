# Local QR generator
Local and simple QR generator with no dependency, no telemetry, no BS, with minimal UI.

## Supported QR formats
Currently, this generator supports QR versions 1-5 with ECC L-M-Q-H.
In terms of data byte length, it can go up to 106B with version 5 ECC L.

## What can it encode ?
As of now this generator only supports text input, so it can encode :
- text and number
- URLs
It can also encode the followings, as long as you write them in full and correct url format:
- Mail links (`mailto:x.x@x.x`)
- Tel links (`tel:+xx ...`)
- All other text based links (like wifi sharing)

## Cutomization features
- Color picker tool : color wheel (needs work honestly), hex and RGB fields
- Transparent background (On by default, white background if deactivated)

## Considered updates
- More QR versions, I'm thinking up to v.9 at first
- Micro QRs
- Image encoding
- Mode selection to better support all link formats
- Better UI

## Notes:
Some files are imported with credits to whom it concerns.
As a 2 days project, and even though I have done some passionate reading on QR maths and matrix computation, I used Github Copilot to save time on implementing the computation and modulation placement
