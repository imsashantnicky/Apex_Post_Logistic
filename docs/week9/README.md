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

## Android: the use cases in light and dark

Taken on 28 December 2026 with the Debug build against the live API, on the **Android emulator** (Android 16), not on a
phone: the development PC is a virtual machine, and no phone can be connected to it.

- The camera shows a virtual room with the picture of a parcel label on the wall, seen at an angle. The original label is
  in uc1-scanner-preview (light) and uc2-intake. The dark preview uses an enlarged QR code, and the accepted scan uses
  one that was corrected for the angle, because it is read more reliably.
- The location is a fixed test position in Delhi, not a GPS measurement.
- The CSV import ran as administrator, everything else as test courier CR-101. For uc5-progress the answers of the API
  were delayed by 2.5 seconds each, because the import is otherwise too fast for a screenshot. The imported test rows
  were deleted afterwards.
- A flash lasts 0.6 seconds, so those images were taken with the faster screenshot command of the emulator. That is why
  they are larger.

| Image | Light | Dark | What it proves |
| --- | --- | --- | --- |
| uc1-scanner-preview | [light](android-light/uc1-scanner-preview.png) | [dark](android-dark/uc1-scanner-preview.png) | The live camera picture with the scan frame, after the permission was given |
| scan-flash-accepted | [light](android-light/scan-flash-accepted.png) | [dark](android-dark/scan-flash-accepted.png) | A label that the API knows: the green flash with a tick |
| scan-flash-rejected | [light](android-light/scan-flash-rejected.png) | [dark](android-dark/scan-flash-rejected.png) | A number that is refused: the red flash with a cross |
| uc1-found | [light](android-light/uc1-found.png) | [dark](android-dark/uc1-found.png) | A known number opens the details of that shipment |
| uc1-create-shipment | [light](android-light/uc1-create-shipment.png) | [dark](android-dark/uc1-create-shipment.png) | An unknown number offers Create shipment |
| permission-camera-denied | [light](android-light/permission-camera-denied.png) | [dark](android-dark/permission-camera-denied.png) | After a refusal: why the camera is needed, and Try again |
| permission-camera-denied-permanently | [light](android-light/permission-camera-denied-permanently.png) | [dark](android-dark/permission-camera-denied-permanently.png) | After a permanent refusal: Open settings |
| permission-location-denied | [light](android-light/permission-location-denied.png) | [dark](android-dark/permission-location-denied.png) | After a refusal: why the location is needed, and Try again |
| permission-location-denied-permanently | [light](android-light/permission-location-denied-permanently.png) | [dark](android-dark/permission-location-denied-permanently.png) | After a permanent refusal: Open settings |
| uc2-intake | [light](android-light/uc2-intake.png) | [dark](android-dark/uc2-intake.png) | An intake with a photo that was taken in the app, and its size |
| uc2-intake-location | [light](android-light/uc2-intake-location.png) | [dark](android-dark/uc2-intake-location.png) | The rest of the same page: the location with its accuracy and time |
| uc2-details-intake | [light](android-light/uc2-details-intake.png) | [dark](android-dark/uc2-details-intake.png) | The details page shows the latest intake with its photo |
| uc3-bag-items | [light](android-light/uc3-bag-items.png) | [dark](android-dark/uc3-bag-items.png) | The parcels of the bag, grouped by city, with the count |
| uc3-duplicate-rejected | [light](android-light/uc3-duplicate-rejected.png) | [dark](android-dark/uc3-duplicate-rejected.png) | The same parcel is refused the second time, and the count stays at 3 |
| uc3-summary | [light](android-light/uc3-summary.png) | [dark](android-dark/uc3-summary.png) | The closed bag: parcels, refused duplicates and duration |
| uc4-label | [light](android-light/uc4-label.png) | [dark](android-dark/uc4-label.png) | The QR code and the Code 128 barcode; black on white in both themes |
| uc5-preview | [light](android-light/uc5-preview.png) | [dark](android-dark/uc5-preview.png) | The rows of `samples/shipments.csv`, before anything is sent |
| uc5-preview-invalid | [light](android-light/uc5-preview-invalid.png) | [dark](android-dark/uc5-preview-invalid.png) | The four invalid rows, each with its reason |
| uc5-progress | [light](android-light/uc5-progress.png) | [dark](android-dark/uc5-progress.png) | The progress while rows are sent, with Cancel |
| uc5-result-errors | [light](android-light/uc5-result-errors.png) | [dark](android-dark/uc5-result-errors.png) | 9 of 10 rows imported by the live API; it refused the number that already exists (409) |
| uc6-branches-by-distance | [light](android-light/uc6-branches-by-distance.png) | [dark](android-dark/uc6-branches-by-distance.png) | The branches, nearest first, with the accuracy of the location |
| uc7-summary | [light](android-light/uc7-summary.png) | [dark](android-dark/uc7-summary.png) | The totals of the day above the list |
| uc7-saved-file | [light](android-light/uc7-saved-file.png) | [dark](android-dark/uc7-saved-file.png) | The path of the saved CSV file |
| settings-system | [light](android-light/settings-system.png) | [dark](android-dark/settings-system.png) | System is chosen, and the app follows the light or dark mode of Android |
| settings-light | [light](android-light/settings-light.png) | [dark](android-dark/settings-light.png) | Light is chosen: the app stays light, also when Android is dark |
| settings-dark | [light](android-light/settings-dark.png) | [dark](android-dark/settings-dark.png) | Dark is chosen: the app stays dark, also when Android is light |

### Dispatch bag limit

For decision D7. The limit was set to 2 for the test.

| Image | What it proves |
| --- | --- |
| [d7-default-limit](decisions/d7-default-limit.png) | The limit is 20 by default |
| [d7-limit-2](decisions/d7-limit-2.png) | The limit is changed to 2 |
| [d7-unknown-number](decisions/d7-unknown-number.png) | An unknown number is refused, and the count stays at 1 |
| [d7-full-bag](decisions/d7-full-bag.png) | A third parcel is refused when 2 of 2 are in the bag |
| [d7-limit-back-to-20](decisions/d7-limit-back-to-20.png) | The limit is 20 again |

### Duplicates in the dispatch bag

For decision D7, after the correction of the duplicate count.

| Image | What it proves |
| --- | --- |
| [d7-same-label-summary](decisions/d7-same-label-summary.png) | The label of APX-20000001 was refused 3 times: once after another parcel, which counts, and twice without one, which does not. The summary shows 1 |
| [d7-typed-duplicate-summary](decisions/d7-typed-duplicate-summary.png) | A number that is typed is a new scan each time: added once, refused twice, and both count |

### One continuous run

These eight images replace the screen recording, as agreed with the trainer. They were taken on 28 December 2026 between
14:58 and 15:09 on the Android emulator, in one session of the app and in this order, as test courier CR-101. Every
number was read by the camera; nothing was typed.

| Step | What it proves |
| --- | --- |
| [01-scan](flow/01-scan.png) | The scanner with the label of APX-20000001 in the frame, just before it was read |
| [02-details](flow/02-details.png) | The scan opened the details of that parcel; it has no intake yet |
| [03-intake-photo](flow/03-intake-photo.png) | Receive at counter: the photo was taken with the camera and saved (60 KB) |
| [04-intake-location](flow/04-intake-location.png) | Mark received here: the location with its accuracy and time |
| [05-details-again](flow/05-details-again.png) | After saving, the details show the intake with photo, condition and location |
| [06-bag-3-parcels](flow/06-bag-3-parcels.png) | Three scanned parcels in the dispatch bag, grouped by city |
| [07-duplicate-rejected](flow/07-duplicate-rejected.png) | APX-20000001 is scanned again and refused; the count stays at 3 |
| [08-bag-summary](flow/08-bag-summary.png) | The closed bag with its three parcels, the refused duplicates and the duration |

- Between steps 05 and 06 a first bag was filled and closed. It is not shown, because its list was photographed too early.
- The summary counts 2 duplicates, but only one was scanned on purpose: the slow virtual camera missed a label that
  stayed in view, and the app counted it again. This was corrected after the run (see
  [Duplicates in the dispatch bag](#duplicates-in-the-dispatch-bag)).
- The read times on the screen are those of the virtual camera. They say nothing about a phone.

### A label of the app, scanned

[own-label-scanned](own-label-scanned.png) shows the label page of APX-20000003, scanned by the app. The text "Looking
for APX-20000003" appears only after the camera has read the number, and the status bar shows that the camera is in use.
This is the emulator, with a picture of the label page in its virtual room. It is not a phone in front of a laptop.

## Personal evidence

The trainer agreed to these replacements.

| Planned | Now |
| --- | --- |
| Handwritten summary of the decisions | [decisions-summary.txt](decisions-summary.txt), drafted by Claude Code |
| Screen recording | [One continuous run](#one-continuous-run), eight screenshots |
| A parcel with my handwriting, and the trainer's code | Not needed any more |
| My own label, scanned with my phone | A label of the app, scanned by the emulator: [own-label-scanned](own-label-scanned.png) |
