HEARTCARE DATABASE
==================

Database engine : SQLite
Database file   : heartcare_history.db3
Runtime location: FileSystem.AppDataDirectory
Face folder     : FileSystem.AppDataDirectory/Faces

Tables:
1. Users
   - account data
   - role
   - age and gender
   - face registration status
   - registered face photo path

2. MonitoringHistoryItem
   - BPM monitoring history
   - rule-based result
   - fuzzy result
   - ANN result
   - activity and explanation

3. FaceTemplates
   - UserId and username
   - biometric algorithm name
   - LBPH biometric descriptor in Base64
   - descriptor length
   - registered photo path
   - created and updated time

4. FaceVerificationRecords
   - username
   - registered face photo path
   - verification photo path
   - Matched or Rejected result
   - similarity score
   - minimum required score
   - match status
   - verification details and time

FACE VERIFICATION PROCESS
=========================
1. Registration photo must contain exactly one detectable face.
2. The face is detected using OpenCV Haar Cascade.
3. The face region is normalized and converted into an LBPH biometric descriptor.
4. The descriptor is stored in the FaceTemplates table.
5. During login, the new face photo is processed with the same algorithm.
6. The two descriptors are compared using Chi-Square distance.
7. Dashboard access is allowed only when the similarity score reaches the minimum threshold.
8. Accepted and rejected attempts are stored in FaceVerificationRecords.

SECURITY NOTE
=============
This version performs actual local biometric-feature comparison and no longer accepts a photo merely because a file exists. It does not yet include liveness detection or anti-spoofing, so it is suitable for a classroom application/demo and not for production medical authentication.

DASHBOARD DATA ISOLATION
========================
- Patient dashboard displays the currently logged-in account.
- BPM history is filtered by UserId/username.
- A newly registered account does not display another patient's history.
