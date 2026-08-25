# Applying the Milestone 1 overlay

This ZIP is intentionally rooted at the repository root. Extract its contents
over a current clone of `SASD-Finance-Control`.

The overlay updates the empty solution and initial console skeleton to the first
Windows Forms application shell. Existing product documentation and repository
history are not removed.

Recommended Git workflow:

```powershell
git switch -c feature/milestone-1-application-shell
# Extract the ZIP into the repository root.

git status
dotnet restore Sasd.FinanceControl.sln
dotnet build Sasd.FinanceControl.sln -c Release --no-restore
dotnet test Sasd.FinanceControl.sln -c Release --no-build

git add .
git commit -m "feat: implement milestone 1 application shell"
```

Review `docs/architecture/MILESTONE-1-IMPLEMENTATION.md` for the implementation
boundary and deferred features.
