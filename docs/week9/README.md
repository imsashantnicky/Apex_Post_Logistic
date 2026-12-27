# Week 9: screenshots of ApexPost Branch

All data is fictional. [WEEK9-DESIGN.md](../../WEEK9-DESIGN.md) explains the features. An image is
linked only when it exists.

## Windows: what is different there

Taken on 26 and 27 December 2026 with the Debug build against the live API. The PC has no camera. The parcel in the
pictures is a drawing.

| Image | What it proves |
| --- | --- |
| [windows-fallback-scanner](windows-fallback-scanner.png) | Without camera scanning the page says so, and the tracking number can be typed |
| [windows-fallback-camera](windows-fallback-camera.png) | Without a camera an image file is chosen; it is saved with the intake and its size is shown |
| [windows-fallback-gps](windows-fallback-gps.png) | Without a location the branch finder says "Location isn't available" and still lists the branches |
| [windows-file-save](windows-file-save.png) | The day report was saved as CSV, and the page shows the path |
| [windows-permission-location-blocked](windows-permission-location-blocked.png) | Location is switched off in Windows: the app explains why it needs it and offers Open settings |

## Windows: the use cases in light and dark

Taken on 27 December 2026 on the same PC. The tracking numbers were typed, not scanned. The location is an estimate of
Windows, accurate to 8 km. The CSV import ran as administrator, everything else as test courier CR-101.

| Image | Light | Dark | What it proves |
| --- | --- | --- | --- |
| uc1-found | [light](windows-light/uc1-found.png) | [dark](windows-dark/uc1-found.png) | A known number opens the details of that shipment |
| uc1-create-shipment | [light](windows-light/uc1-create-shipment.png) | [dark](windows-dark/uc1-create-shipment.png) | An unknown number offers Create shipment |
| uc2-intake | [light](windows-light/uc2-intake.png) | [dark](windows-dark/uc2-intake.png) | An intake with a photo, a condition and a note |
| uc2-intake-location | [light](windows-light/uc2-intake-location.png) | [dark](windows-dark/uc2-intake-location.png) | The rest of the same page: the location with its accuracy and time |
| uc2-details-intake | [light](windows-light/uc2-details-intake.png) | [dark](windows-dark/uc2-details-intake.png) | The details page shows the latest intake with its photo |
| uc3-bag-items | [light](windows-light/uc3-bag-items.png) | [dark](windows-dark/uc3-bag-items.png) | The parcels of the bag, grouped by city, with the count |
| uc3-duplicate-rejected | [light](windows-light/uc3-duplicate-rejected.png) | [dark](windows-dark/uc3-duplicate-rejected.png) | The same parcel is refused the second time, and the count stays at 3 |
| uc3-summary | [light](windows-light/uc3-summary.png) | [dark](windows-dark/uc3-summary.png) | The closed bag: parcels, refused duplicates and duration |
| uc4-label | [light](windows-light/uc4-label.png) | [dark](windows-dark/uc4-label.png) | The QR code and the Code 128 barcode; black on white in both themes |
| uc5-preview | [light](windows-light/uc5-preview.png) | [dark](windows-dark/uc5-preview.png) | The valid rows of `samples/shipments.csv`, before anything is sent |
| uc5-preview-invalid | [light](windows-light/uc5-preview-invalid.png) | [dark](windows-dark/uc5-preview-invalid.png) | The four invalid rows, each with its reason |
| uc5-progress | [light](windows-light/uc5-progress.png) | [dark](windows-dark/uc5-progress.png) | The progress while rows are sent, with Cancel |
| uc5-result-errors | [light](windows-light/uc5-result-errors.png) | [dark](windows-dark/uc5-result-errors.png) | 9 of 10 rows imported by the live API; it refused the number that already exists (409) |
| uc6-branches-by-distance | [light](windows-light/uc6-branches-by-distance.png) | [dark](windows-dark/uc6-branches-by-distance.png) | The branches, nearest first, with the accuracy of the location |
| uc7-summary | [light](windows-light/uc7-summary.png) | [dark](windows-dark/uc7-summary.png) | The totals of the day above the list |
| uc7-saved-file | [light](windows-light/uc7-saved-file.png) | [dark](windows-dark/uc7-saved-file.png) | The path of the saved CSV file |
| settings-system | [light](windows-light/settings-system.png) | [dark](windows-dark/settings-system.png) | System is chosen, and the app follows the light or dark mode of Windows |
| settings-light, settings-dark | [light](windows-light/settings-light.png) | [dark](windows-dark/settings-dark.png) | Light or Dark is chosen and used |

## Android phone

**Missing: no image has been taken on Android yet.** The Android emulator crashes on the development PC, which is itself a
virtual machine, so these need a real phone. The features below can't be shown on Windows. Each image is needed as
`android-light/<name>.png` and `android-dark/<name>.png`; the use cases above are wanted from the phone too.

| Image | What it proves |
| --- | --- |
| uc1-scanner-preview | The live camera picture with the scan frame, after the permission was given |
| permission-camera-denied | After a refusal: why the camera is needed, and Try again |
| permission-camera-denied-permanently | After a permanent refusal: Open settings |
| permission-location-denied | After a refusal: why the location is needed, and Try again |
| permission-location-denied-permanently | After a permanent refusal: Open settings |

## Personal evidence

Placeholders: I add these files myself.

| File | What it shows | Status |
| --- | --- | --- |
| TODO | My own label, scanned with my phone | To be added |
| TODO | A parcel with my handwriting | To be added |
| TODO | The trainer's code, scanned | To be added |
| TODO | The screen recording | To be added |
| `decisions-handwritten.jpg` | My handwritten summary of the decisions | To be added |
