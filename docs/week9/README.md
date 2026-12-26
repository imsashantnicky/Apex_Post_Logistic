# Week 9: screenshots of ApexPost Branch

All data is fictional. [WEEK9-DESIGN.md](../../WEEK9-DESIGN.md) explains the features. An image is
linked only when it exists.

## Windows

Taken on 26 December 2026 with the Debug build against the live API, signed in as test courier CR-101. The PC has no
camera. The parcel in the pictures is a drawing.

| Image | What it proves |
| --- | --- |
| [windows-fallback-scanner](windows-fallback-scanner.png) | Without camera scanning the page says so, and the tracking number can be typed |
| [windows-fallback-camera](windows-fallback-camera.png) | Without a camera an image file is chosen; it is saved with the intake and its size is shown |
| windows-fallback-gps – **missing** | Without a location the branch finder says "Location isn't available" and still lists the branches |
| [windows-file-save](windows-file-save.png) | The day report was saved as CSV, and the page shows the path |

## Android phone

**Missing: none of these images has been taken yet.** Each one is needed twice, as `android-light/<name>.png` and
`android-dark/<name>.png`.

| Image | What it proves |
| --- | --- |
| uc1-scanner-preview | The live camera picture with the scan frame, after the permission was given |
| uc1-found | A scanned label opens the details of that shipment |
| uc1-create-shipment | An unknown number offers Create shipment with the number filled in |
| uc2-intake | Photo, condition and location of one intake |
| uc2-details-intake | The details page shows the latest intake with its photo |
| uc3-bag-items | The parcels of the bag, grouped by city, with the count |
| uc3-duplicate-rejected | The same parcel is refused the second time |
| uc3-summary | The summary of the closed bag: parcels, refused duplicates and duration |
| uc4-label | The label with the QR code and the Code 128 barcode; black on white in both themes |
| uc5-preview | The valid and the invalid rows of the CSV file, with reasons |
| uc5-progress | The progress while rows are sent |
| uc5-result-errors | The result, with the row that the API refused |
| uc6-branches-by-distance | The branches, nearest first |
| uc7-summary | The totals of the day above the list |
| uc7-saved-file | The path of the saved CSV file |
| permission-camera-denied | After a refusal: why the camera is needed, and Try again |
| permission-camera-denied-permanently | After a permanent refusal: Open settings |
| permission-location-denied | After a refusal: why the location is needed, and Try again |
| permission-location-denied-permanently | After a permanent refusal: Open settings |
| settings-system | System is chosen, and the app follows the phone |
| settings-light | Light is chosen and stays, whatever the phone uses |
| settings-dark | Dark is chosen and stays, whatever the phone uses |

## Personal evidence

Placeholders: I add these files myself.

| File | What it shows | Status |
| --- | --- | --- |
| TODO | My own label, scanned with my phone | To be added |
| TODO | A parcel with my handwriting | To be added |
| TODO | The trainer's code, scanned | To be added |
| TODO | The screen recording | To be added |
| `decisions-handwritten.jpg` | My handwritten summary of the decisions | To be added |
