# Decisions -- Week 9

**Project:** ApexPost Logistics - Week 9 Branch Operations Toolkit\
**Name:** Sashant Pratap Singh\
**Date:** 28 December 2026\
**Repository:** <https://github.com/imsashantnicky/Apex_Post_Logistic>\
**Purpose:** Record the reasoning behind the Week 9 implementation
choices.\
**Measurement status:** The app was tested on Windows and on an Android
emulator. No phone could be connected to the development PC, which is a
virtual machine. What only a phone can measure is marked *open*: the scan
times (D1), the photo sizes of a real camera (D2) and the GPS fixes (D3).\
**Author note:** Claude Code drafted this document from the code and the
screenshots, with the permission of the trainer.

------------------------------------------------------------------------

## D1 --- Barcode library

### Options

-   **ZXing.Net.Maui** --- made for .NET MAUI; it scans on Android and
    also draws QR codes.
-   **BarcodeScanning.Native.Maui** --- another scanner library for .NET
    MAUI. It was not tested.
-   A platform-specific scanner implementation --- potentially offers
    more platform control, but would add platform-specific code to
    maintain.

### Measurements

The table is for the decode time that the scanner page shows, with the same
UC4 label on a laptop screen and on paper. It needs a phone, so every value
is still open.

| Attempt | Laptop screen (ms) | Paper label (ms) | Read OK? |
| --- | --- | --- | --- |
| 1 | *open* | *open* | *open* |
| 2 | *open* | *open* | *open* |
| 3 | *open* | *open* | *open* |

-   Did I test `BarcodeScanning.Native.Maui`? No. Only ZXing.Net.Maui was
    built into the app, so there is no speed comparison.
-   Does scanning work on Windows? No. The library has no camera reader
    there. The page says so and the number is typed
    (`docs/week9/windows-fallback-scanner.png`).
-   Does scanning work on Android? Yes on the emulator: the virtual camera
    read a label and the app opened the shipment
    (`docs/week9/android-light/scan-flash-accepted.png`). Its speed is not
    listed, because an emulator says nothing about the speed of a phone.

### Choice

ZXing.Net.Maui 0.10.4 scans the labels and draws the QR code of the label
page. It was chosen because it does both in one package and because it read
the labels on Android. On Windows it can't scan, so the number is typed.

It does not draw the Code 128 barcode. Our own code does that:
`Drawing/Code128.cs` makes the bars and `Views/Controls/Code128View.cs` draws
them. The reason is that the library failed on Windows for this format at
every size and margin that was tried.

The choice is not based on speed. The scan times on a phone are still open.

### Trade-off I accepted

Using one shared MAUI scanner integration can reduce duplicated code,
but camera and scanning support may differ by platform. Here the library
can't scan on Windows, so a PC user has to type every number.

### With more time I would

Repeat the tests with more labels, different barcode sizes, glare, low
light, and different distances. Compare both libraries using the same
device and test conditions before deciding whether migration is
worthwhile.

**Evidence:** `docs/week9/android-light/scan-flash-accepted.png`,
`docs/week9/windows-fallback-scanner.png`\
**Result summary:** reading works on Android and is replaced by typing on
Windows. The times in the table are open: they need a phone.

------------------------------------------------------------------------

## D2 --- Photo quality vs. file size

### Options

-   Save the camera's original photo without resizing or recompressing
    it.
-   Resize and/or compress the photo before saving it.
-   Keep a full-size original for debugging and compare it with the
    version selected for normal use.

### Measurements

The table is for one photo of a parcel, saved in both versions. It needs the
camera of a phone, so every value is still open.

| Version | Width x height | File size (KB) |
| --- | --- | --- |
| Full-size original | *open* | *open* |
| Saved version | *open* | *open* |

-   Where is the photo stored? Only on the device, in the folder `intake`
    of the app's own data folder. The API has no photo upload.
-   When are old photos deleted? 30 days after the intake was saved
    (`PhotoRetentionDays` in `Services/IntakeSettings.cs`). The app checks
    at every start and every time an intake is saved. The intake record
    stays, and the details page then shows a placeholder. A photo that no
    saved intake uses is deleted when the next intake is saved.

### Choice

Every photo is made smaller before it is saved. The longest side is at most
1600 pixels and the JPEG quality is 75 (`MaximumPhotoPixels` and
`PhotoQuality` in `Services/IntakeSettings.cs`). The reason is that the photos
stay on the device, so small files matter, while the photo must still show
the parcel and its label.

These two values are an estimate. They were not compared with an original on
a phone, so that measurement is still open.

### Trade-off I accepted

Smaller photos use less storage on the device, but making them smaller can
remove detail, such as small print on a label. That detail is lost, because
the original is not kept.

Deleting photos after 30 days limits the storage and how long pictures of
parcels stay on the device. After that, a photo can no longer prove the
condition of a parcel; only the condition and the notes remain.

### With more time I would

Test several quality levels with small printed text, barcodes, and
low-light images. I would also ask the business whether 30 days is long
enough for complaints, and keep the photo of a damaged parcel longer.

**Evidence:** `docs/week9/android-light/uc2-intake.png` shows the photo and its
saved size on the intake page.\
**Result summary:** open. The photo in that image comes from the virtual
camera of the emulator, which has much less detail than a real photo, so its
66 KB are not in the table.

------------------------------------------------------------------------

## D3 --- GPS accuracy vs. speed

### Options

-   **Medium accuracy:** a reasonable candidate when approximate
    branch/parcel location is sufficient and a faster fix or lower power
    use is preferred.
-   **High accuracy:** a candidate when a more precise location is
    important, although it can take longer and use more battery.
-   **Last-known location:** an answer without waiting, but it can be old
    and belong to another place.

### Measurements

The table is for three attempts per combination, with the time and the
accuracy that the intake page shows. It needs the GPS of a phone, so every
value is still open.

| Place | Accuracy mode | Attempt | Time to fix (ms) | Reported accuracy (m) |
| --- | --- | --- | --- | --- |
| Indoors | Medium | 1 | *open* | *open* |
| Indoors | Medium | 2 | *open* | *open* |
| Indoors | Medium | 3 | *open* | *open* |
| Indoors | High | 1 | *open* | *open* |
| Indoors | High | 2 | *open* | *open* |
| Indoors | High | 3 | *open* | *open* |
| Outdoors | Medium | 1 | *open* | *open* |
| Outdoors | Medium | 2 | *open* | *open* |
| Outdoors | Medium | 3 | *open* | *open* |
| Outdoors | High | 1 | *open* | *open* |
| Outdoors | High | 2 | *open* | *open* |
| Outdoors | High | 3 | *open* | *open* |

-   Selected accuracy mode: Medium (`LocationAccuracy` in
    `Services/IntakeSettings.cs`). The intake page has a switch "High
    accuracy (test)" for the comparison.
-   Timeout: 10 seconds (`LocationTimeout` in the same file).
-   Last-known location used? No. The app always asks for a new location.
    Without one in time it says "No location was found in time. Try again
    near a window or outdoors.", and the intake can still be saved.

### Choice

The app uses medium accuracy, waits at most 10 seconds and never uses the
last-known location. The reason is that the intake only has to show at which
counter a parcel was received, so a quick answer is worth more than the last
few metres. An old position could name the wrong counter.

This was decided without GPS measurements. They need a phone and are still
open.

### Trade-off I accepted

A faster or lower-power location request may be less precise. A
high-accuracy request may improve precision but can take longer,
particularly indoors. GPS accuracy is an estimate and should not be
treated as exact proof of a parcel's position.

### With more time I would

Test at multiple indoor and outdoor locations and under different
network conditions. I would compare medians as well as individual
attempts, and verify how timeout, cancellation, permission denial, and
stale locations are handled.

**Evidence:** `docs/week9/android-light/uc2-intake-location.png` shows the
page with accuracy and time.\
**Result summary:** open. The app was run on an emulator, which gets a
position that is typed in. Its time and its "5 m" are not GPS measurements,
so they are not in the table.

------------------------------------------------------------------------

## D4 --- Permission timing and denial

### Options

-   Request camera/location permission when the user first enters a
    feature that needs it.
-   Request permission earlier, before the feature is used.
-   Explain why a permission is needed and provide a recovery path when
    permission is denied or permanently denied.

### Observations

Run on the Android emulator (Android 16). Each image exists in light and dark.

| Test | Observed result | Screenshot |
| --- | --- | --- |
| Camera refused once | "Permission needed" explains that the camera scans labels and takes photos, with Cancel and Try again | [light](docs/week9/android-light/permission-camera-denied.png), [dark](docs/week9/android-dark/permission-camera-denied.png) |
| Camera denied permanently | "Permission blocked" gives the same reason and offers Open settings | [light](docs/week9/android-light/permission-camera-denied-permanently.png), [dark](docs/week9/android-dark/permission-camera-denied-permanently.png) |
| Location refused once | "Permission needed" explains that the location records where a parcel is received and finds the nearest branch, with Cancel and Try again | [light](docs/week9/android-light/permission-location-denied.png), [dark](docs/week9/android-dark/permission-location-denied.png) |
| Location denied permanently | "Permission blocked" gives the same reason and offers Open settings; the list of branches stays usable | [light](docs/week9/android-light/permission-location-denied-permanently.png), [dark](docs/week9/android-dark/permission-location-denied-permanently.png) |

### Choice

The app asks when the feature is opened: for the camera on the scanner page
and at Take photo, for the location at Mark received here and Find the
nearest branch. The reason is that the user then sees why the permission is
needed. `PermissionService` is the only place that asks.

After a refusal the app explains the reason and offers Try again, or Open
settings when Android no longer asks. The work can always go on: the number
can be typed, the intake can be saved without a photo or a location, and the
branches are listed without distances. The test needed no change.

### Trade-off I accepted

Contextual permission requests can interrupt the workflow at the moment
the feature is needed. Asking too early can confuse users and lead them
to deny access before they understand its purpose.

### With more time I would

Test three cases that were not tried:

-   "Only this time": the permission ends when the app is closed for a while.
-   A permission that is taken away in the Android settings while an intake
    is half filled in. Android then restarts the app, and the notes could be
    lost.
-   An older Android version, where the questions look and behave differently.

**Evidence:** the eight images in the table.

------------------------------------------------------------------------

## D5 --- CSV import when rows contain errors

### Options

-   Reject the entire CSV if any row is invalid.
-   Import valid rows and report invalid rows.
-   Import valid rows while separately reporting duplicate/conflict
    responses such as HTTP 409.

### Measurements

`samples/shipments.csv` (14 rows), imported with the Windows app into the
live API. The counts are read from the screenshots below.

| Result | Count |
| --- | --- |
| Valid rows | 10 |
| Invalid rows | 4 |
| Created shipments | 9 |
| HTTP 409 conflicts | 1 |

### Choice

The valid rows are imported and the others are reported. The reason is that
one bad row should not stop the good ones, and the user must see which rows
were left out.

-   The preview shows the valid and the invalid rows, each invalid one
    with its reason. Invalid rows are never sent.
-   A tracking number that is repeated inside the file is invalid from its
    second row on, and the reason names the first row. Without this check
    the API would answer 409, which looks as if the shipment had existed
    before the import.
-   Each valid row is sent on its own. A 409 or another refusal is shown on
    its row as Refused, counted separately, and the import continues.
-   A file with a wrong header or more than 200 rows is refused as a whole.
    On Android the picker also offers plain text and Excel types, because
    file apps report CSV files that way; the header check refuses the rest.

In the test 9 of the 10 valid rows were created, and `APX-20000001` was
refused because it already existed. The import on the Android emulator gave
the same counts.

### Trade-off I accepted

Continuing past invalid rows can save time when a file contains mostly
valid data, but it requires clear row-level feedback so the user knows
what was not imported. Rejecting the whole file is simpler to reason
about, but one bad row can block otherwise valid records.

### With more time I would

Test repeated imports and a connection that fails in the middle of an
import, and check the numbers against the API before the import, so that
a 409 is already visible in the preview. I would ensure the result can be reconciled with the source CSV
without accidentally creating duplicate shipments.

**Evidence:** `docs/week9/windows-light/uc5-preview-invalid.png`,
`docs/week9/windows-light/uc5-result-errors.png`,
`docs/week9/android-light/uc5-result-errors.png`

------------------------------------------------------------------------

## D6 --- Pass the object or pass an ID

### Options

-   Pass the complete `DispatchBag` object when the next operation needs
    the bag's current state or related data.
-   Pass only a stable identifier, such as a bag ID or tracking number,
    when the receiver can retrieve the authoritative record.
-   Pass a small purpose-built DTO when only a limited set of fields is
    required across a boundary.

### Choice

The bag is passed as an object, and a shipment is passed as its tracking
number. The reason is where the data lives: the bag exists only on this
device, so there is no ID that could be looked up. A shipment lives in the
API, and loading it again shows its current state. A DTO was not needed,
because no page needs only a part of the bag.

In the code (`src/ApexPost.Branch`):

-   Object: `CloseBagAsync` in `ViewModels/DispatchBagViewModel.cs` passes the
    closed `DispatchBag` to the summary page. `ScanAsync` in the same file
    passes the open bag to the scanner, which adds parcels to it.
-   ID: `DetailsOf`, `EditOf`, `IntakeOf` and `LabelOf` in `AppRoutes.cs` pass
    only the tracking number.
-   Shell hands an object over once (`ShellNavigationQueryParameters`) and
    then forgets it.

### Trade-off I accepted

Passing a full object can avoid repeated lookups, but it can also carry
stale state and create tighter coupling. Passing an ID makes the
boundary smaller and allows the receiver to load current state, but adds
a lookup and may require error handling if the record no longer exists.

### With more time I would

Review the app's navigation and service/API boundaries to ensure domain
entities are not accidentally serialized or passed through UI navigation
when a small DTO or identifier would be clearer. I would add tests for
missing IDs and stale state where relevant.

**Evidence:** the methods named above.

-   Tracking number: [02-details](docs/week9/flow/02-details.png). The scanner
    passed only APX-20000001; the page loaded everything else from the API.
-   Object: [uc3-summary](docs/week9/android-light/uc3-summary.png) shows the
    bag that was passed.

------------------------------------------------------------------------

## D7 --- Dispatch bag rules

### Measurements and observations

Tested on the Android emulator with typed numbers; the test "Same label again"
used the virtual camera. The limit was set to 2 for the test and back to 20
afterwards.

| Scenario | Expected | Actual result | Screenshot |
| --- | --- | --- | --- |
| Default limit | A sensible limit without any setting | 20 | [Settings](docs/week9/decisions/d7-default-limit.png) |
| Unknown number | A clear message, nothing added | "There is no shipment APX-20009999."; the count stayed at 1 of 2 | [image](docs/week9/decisions/d7-unknown-number.png) |
| Bag at its limit | The limit is kept | "The bag is full. APX-20000004 was not added. Close the bag first."; 2 of 2 in red | [image](docs/week9/decisions/d7-full-bag.png) |
| Same parcel again | Refused, counted once | "APX-20000001 is already in the bag."; the count stayed at 3, and the summary shows 1 refused duplicate | [image](docs/week9/android-light/uc3-duplicate-rejected.png), [summary](docs/week9/android-light/uc3-summary.png) |
| Same label again, no other parcel in between | Refused, not counted | Refused 3 times in all, once of them after another parcel; the summary shows 1 | [summary](docs/week9/decisions/d7-same-label-summary.png) |
| Same number typed three times | Added once, then refused and counted twice | Refused 2 times; the summary shows 2 | [summary](docs/week9/decisions/d7-typed-duplicate-summary.png) |
| Limit back to 20 | The setting is saved | 20 | [Settings](docs/week9/decisions/d7-limit-back-to-20.png) |

### Choice

A bag holds 20 parcels by default, and Settings can change this from 1 to
100. The reason is that bags differ in size, but a bag without a limit could
become too full. A new limit counts for the next bag, so an open bag never
changes its rules.

A duplicate, an unknown number and a parcel too many are refused with a
message, so the summary lists only parcels that are really in the bag. The
scanner first checks for a duplicate, then for a full bag, and asks the API
last, because the first two need no call.

Every duplicate is refused, but it is counted only when it is certainly a new
scan: after another parcel, when it is typed, or when the scanner was opened
again. The reason is that the camera can miss a label that stays in view. The
app used to count that as a new scan, so one label could raise the count
several times.

### Trade-off I accepted

Strict validation prevents overfilled bags and duplicate dispatch
entries, but it can slow down a user who scans the wrong label or needs
to correct an entry. Clear feedback and a safe correction path are
important.

A label that is taken away and shown again straight after is refused but not
counted, because the app can't tell this from a missed reading. The count can
be too low, but the camera no longer makes it too high.

### With more time I would

Try two things that were not tested:

-   Close the app with an open bag. The bag is only in memory, so I expect it
    to be lost. Saving it on the device would solve that.
-   Pack the same parcel on two devices at the same time. Each app knows only
    its own bag, so I expect both to accept it.

**Evidence:** the images in the table.

------------------------------------------------------------------------

## D8 --- Windows fallback

### Options

-   **Hide the features** that need a camera on Windows. This is the least
    work, but an intake or a dispatch bag could then not be done on a PC.
-   **Keep the features and replace only the missing part:** type the number
    and choose an image file. This needs no extra library.
-   **Add a scanner for Windows,** with a second library or our own code. It
    would work only on a PC with a camera and would have to be maintained
    separately.

### Observations

Run on Windows 11, on a PC without a camera and without GPS.

| Feature | Observed behaviour on Windows | Evidence |
| --- | --- | --- |
| Scanner (UC1) | "Camera scanning isn't available on this device." The number is typed and used in the same way | [image](docs/week9/windows-fallback-scanner.png) |
| Photo of the intake (UC2) | An image file is chosen instead of taking a photo; it is saved with the intake | [image](docs/week9/windows-fallback-camera.png) |
| Dispatch bag (UC3) | Works completely, with typed numbers | [image](docs/week9/windows-light/uc3-bag-items.png) |
| Label (UC4) | The QR code and the barcode are drawn as on Android | [image](docs/week9/windows-light/uc4-label.png) |
| Location (UC2, UC6) | Windows gives an estimate. When it is not allowed, the page says so and lists the branches without distances | [image](docs/week9/windows-fallback-gps.png) |

### Choice

Every feature stays on Windows, and only the two that need a camera have a
replacement: the tracking number is typed, and an image file is chosen when
there is no camera. The reason is that the work can then be finished on a PC
too, and that typing also helps on Android when a label can't be read or the
camera is refused.

`Services/DeviceCapabilities.cs` is asked first, so nothing is started that
the device can't do, and the page says what is not available.

### Trade-off I accepted

A platform-aware fallback can keep shared workflows available on
Windows, but the experience may not be identical to Android. Separate
platform implementations can improve device integration but increase
maintenance and testing effort.

### With more time I would

Try three things that were not tested:

-   A PC with a webcam: the app should then offer to take the photo itself.
-   A USB barcode scanner. Most of them type like a keyboard, so the number
    field might work with one without any change.
-   A PC with Windows 10, because only Windows 11 was used.

**Evidence:** the images in the table.

------------------------------------------------------------------------

## Checklist

-   [ ] D1: six scan times on a phone. Open.
-   [ ] D2: a photo of a real camera, original and saved size. Open.
-   [x] D2: storage place and retention.
-   [ ] D3: twelve GPS fixes on a phone. Open.
-   [x] D3: mode, timeout and last-known location.
-   [x] D4: refusal and permanent refusal of both permissions.
-   [x] D5: the counts of the CSV import.
-   [x] D6: files and methods.
-   [x] D7: default limit, full bag, unknown number and duplicate.
-   [x] D8: the behaviour on Windows.
-   [x] Every linked screenshot exists.

The one-line summary of each decision is in
[decisions-summary.txt](docs/week9/decisions-summary.txt). It replaces the
handwritten page, as agreed with the trainer.
