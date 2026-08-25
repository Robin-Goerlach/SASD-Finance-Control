# SASD Finance Control – Milestone 1 Manifest

Generated implementation overlay for the repository root.

## Validation performed

- XML parse check: all `.csproj`, `.props` files passed.
- JSON parse check: `global.json` and `appsettings.json` passed.
- YAML parse check: GitHub Actions workflow passed.
- Solution check: all 10 project paths referenced by the `.sln` exist.
- Project-reference graph check: all references resolve and no cycles were found.
- Generated C# lexical/delimiter check: 34 source/test files passed.
- Full `dotnet build` was **not** executable in the artifact environment because the .NET SDK is not installed there.
- The included Windows GitHub Actions workflow performs the authoritative restore/build/test after push.

## Files

- `.editorconfig` — `ae228707decb38fa6f4377350ff6de4a42d49511833993d5ffe70bbfb176346a`
- `.github/workflows/dotnet.yml` — `e4f542492b9daf28056a7a2de00dbcf88dd96316f993a692361948078ba95179`
- `APPLY-MILESTONE-1.md` — `0404ca17a46afc25f51cbd2481cfc61eb84f81ac14b899f65fe320e1288c375f`
- `Directory.Build.props` — `4d846d658734797e336a5a07ae1307d84649fe564f455e4c29b3f296311d0da7`
- `Directory.Packages.props` — `91bf28ceb3918edd653b0fef0d3bcaca236067f0492552659b461f76e1f0d2de`
- `Sasd.FinanceControl.sln` — `b0d33eb9170af5ea09ceba47530d9c18b1809d040741461a00a744d25c201572`
- `docs/architecture/MILESTONE-1-IMPLEMENTATION.md` — `fe2f4408abcd13d123f502d12da030aac9ee0ededeb3f4a4af0d8ce29c1be471`
- `global.json` — `84aa96f48aa20d14456121b5ac5f18967f29f7da504c6f886218c701687f47fa`
- `scripts/build.ps1` — `d4e6aaa6bf5791401bf5de3a13256fcefeaf27fee6ce5e31b2b579523f69043e`
- `scripts/test.ps1` — `ce0557dd69f81ce29fba26984a794ae9b6328e50ff0a58cb051ffb7ca88ecda7`
- `src/Sasd.FinanceControl.App/Configuration/ApplicationPaths.cs` — `574658ae68748b040d76c9b55fac6325d28e6c9da108599135f6dbc078c54e57`
- `src/Sasd.FinanceControl.App/Configuration/ConfigurationLoader.cs` — `21d86d22bee925fd56721bd958d391b1a3086855ee6a633bab7ea8cabcdb4d87`
- `src/Sasd.FinanceControl.App/Configuration/ConfigurationValidationException.cs` — `b0ac33258e0bcac060b98c22f88e31e5b852dd90fabf3fb71724d7a0224c5c07`
- `src/Sasd.FinanceControl.App/Configuration/FinanceControlOptions.cs` — `808eb796da02b2e38f7bc57e882122b388a3f625eb2fafd6bead345ee59ba51f`
- `src/Sasd.FinanceControl.App/Forms/MainForm.cs` — `35ba010b5e6c4acab13f7cb581757abfe1ecbbe101fa98a1ca113e19223907f5`
- `src/Sasd.FinanceControl.App/Presentation/IMainView.cs` — `4a5e4e0da801f0a55b149ad322a1b83ec171500203ce78746ab84964226d72c4`
- `src/Sasd.FinanceControl.App/Presentation/MainPresenter.cs` — `45d138617f0cdf2e0c26c127b59656e3a8801c8280328ccf09f2297117a01ebb`
- `src/Sasd.FinanceControl.App/Presentation/NavigationCatalog.cs` — `132521fd4f3dfbe211f00e329669db0439ba01b52f7de916be40365b3487be9e`
- `src/Sasd.FinanceControl.App/Presentation/NavigationRequestedEventArgs.cs` — `c2bf5e94522aca6ea054c1f32fc5ac603f701143b4c234c9b6128bda283b5778`
- `src/Sasd.FinanceControl.App/Presentation/NavigationTarget.cs` — `48ac95b46f7bfc505b30c5072dd20c21ae94782f6b6c9e2595c8346700759edd`
- `src/Sasd.FinanceControl.App/Presentation/PageDescriptor.cs` — `37c32bcb65137a64e25eee33a9c55815488fbad1457e6b12bff092abf4948b09`
- `src/Sasd.FinanceControl.App/Presentation/ShellStatus.cs` — `d020f7181dd156804f2dc23a2a34c15392e9d227de6d120a7eae295601fc2570`
- `src/Sasd.FinanceControl.App/Program.cs` — `0a6ffa17cc6d6bb03325c5d1a2dafebf1a5d117d66bf4e83d94c07c7e9534b27`
- `src/Sasd.FinanceControl.App/Sasd.FinanceControl.App.csproj` — `02c3b6694cb8df883ecc0975df26eb275ee6634d21dee97909b6d43f8c116b50`
- `src/Sasd.FinanceControl.App/Services/GlobalExceptionHandler.cs` — `9cd4805398df07675cfadd44d863516b5da2789f2fa1f85548d355a8dc2927c7`
- `src/Sasd.FinanceControl.App/Services/IUserNotificationService.cs` — `53bbfa2deaa135422152109d37da68f7177533d6ee7d4bbf38ab34085ab83edb`
- `src/Sasd.FinanceControl.App/Services/SingleInstanceGuard.cs` — `245ea7507e9fa2a4bf2430bd0e4d79ad0316d44fb94f6a545cc7d7f27799ef0e`
- `src/Sasd.FinanceControl.App/Services/StartupFailureReporter.cs` — `be75ff24c618c048744fb68385f84d2e5a9fb28d7436d27351a4c1b7c7fd07ea`
- `src/Sasd.FinanceControl.App/Services/WinFormsUserNotificationService.cs` — `b15b4408d32be7fdfe4d7ac146f4965f08cb8474d6e2ccdb3c2a59dd7c93231c`
- `src/Sasd.FinanceControl.App/Views/DashboardView.cs` — `5931448cc6368543b92c8060e34236a4c2cebed8a7fd36bd99fcefbd4876e80f`
- `src/Sasd.FinanceControl.App/Views/PlaceholderView.cs` — `ffa8c57ee7479c3d67bc317bec795e4b19bf01a83f407d1db036bd72baa147eb`
- `src/Sasd.FinanceControl.App/appsettings.json` — `51518b51487b8bc022917c2a739b7857afac9510bb1e581bad7f6d31faf38554`
- `src/Sasd.FinanceControl.Application/Sasd.FinanceControl.Application.csproj` — `e6c2b65faf8b6ed15b9fbc52663632779f9da7caab5bd461681f20c981a80c6a`
- `src/Sasd.FinanceControl.Application/Time/IApplicationClock.cs` — `2af93ac4a32e312c93e4a49115cb21d1802ad073f6a38f2f66a6223c9b2d9f2c`
- `src/Sasd.FinanceControl.Domain/Entities/BankTransaction.cs` — `c1c01c1eaeaaf7d16127db43d083a513385e3c68fadeb837531668b710fd28a7`
- `src/Sasd.FinanceControl.Domain/Entities/Supplier.cs` — `0633f540cb79f5e8be533f319d719fa2081d95aaf72010352ecaebf56b10dd2e`
- `src/Sasd.FinanceControl.Domain/Sasd.FinanceControl.Domain.csproj` — `e44c6aa5d69d0526c6b7961331a2020122c313ee9ea087d1daa3f4e7cab34bad`
- `src/Sasd.FinanceControl.Export/ExportAssemblyMarker.cs` — `a4ec10ed88807211e88a0d1d6915ba6c0342408ff5bc79ce6000d9a7beaa45ef`
- `src/Sasd.FinanceControl.Export/Sasd.FinanceControl.Export.csproj` — `e6c2b65faf8b6ed15b9fbc52663632779f9da7caab5bd461681f20c981a80c6a`
- `src/Sasd.FinanceControl.Import/ImportAssemblyMarker.cs` — `2dd568e48e7f0faf400876a9182081812b9348f7c95f00a9b129278fd2fae29e`
- `src/Sasd.FinanceControl.Import/Sasd.FinanceControl.Import.csproj` — `e6c2b65faf8b6ed15b9fbc52663632779f9da7caab5bd461681f20c981a80c6a`
- `src/Sasd.FinanceControl.Infrastructure/Logging/JsonFileLogger.cs` — `8a5683960e4f4a4f5a85f986dc0a6659704af3133e19a34296f8e523cebf86e3`
- `src/Sasd.FinanceControl.Infrastructure/Logging/JsonFileLoggerProvider.cs` — `8a83a3988e2d4071e53a5dbd59d57690a3d893757d125fea3e7a18ce846f43bf`
- `src/Sasd.FinanceControl.Infrastructure/Sasd.FinanceControl.Infrastructure.csproj` — `4c865806cf552437fea48b15ec96960019fe3f39e7a90157f4f6a95ee19601c2`
- `src/Sasd.FinanceControl.Infrastructure/Time/SystemApplicationClock.cs` — `d0d814b4aeb2397e30344144e32a81501427393550a877c472de0d6145bf0ed8`
- `tests/Sasd.FinanceControl.App.Tests/MainPresenterTests.cs` — `f7b9d682ac9a57bbd15b07286b4c51a591b4286ef741053254b034931847d7e9`
- `tests/Sasd.FinanceControl.App.Tests/NavigationCatalogTests.cs` — `4abaab5b9dda0529c27846f0e8ef9c8ac39e31ca99c7f048c13c4b8016efffd5`
- `tests/Sasd.FinanceControl.App.Tests/Sasd.FinanceControl.App.Tests.csproj` — `4f0b815e730b30ecc6ced369fa2a903a877f87a592aa4efa260b66a7f505a2d1`
- `tests/Sasd.FinanceControl.Application.Tests/ApplicationClockContractTests.cs` — `163318d9b7fbfa878300784f1d424885cdc0522e214c0c8de01833a0efd39774`
- `tests/Sasd.FinanceControl.Application.Tests/Sasd.FinanceControl.Application.Tests.csproj` — `779e1e99acbd8f394227f7d188dd575828c97a419e7779b7286c2594e3da4adf`
- `tests/Sasd.FinanceControl.Architecture.Tests/LayerDependencyTests.cs` — `3903e7b458e7c294601f4bdab349ea19112eae0319d88591892ffd373dcaa4e8`
- `tests/Sasd.FinanceControl.Architecture.Tests/Sasd.FinanceControl.Architecture.Tests.csproj` — `c2862a1803de418ee5726b9b425b4f28281dc335a2726b56e26cc030b53e4cfb`
- `tests/Sasd.FinanceControl.Domain.Tests/BankTransactionTests.cs` — `e135759684e183dd6cb7c19c024d1af7118db1aaf6102445e9d8318abfcdb228`
- `tests/Sasd.FinanceControl.Domain.Tests/Sasd.FinanceControl.Domain.Tests.csproj` — `95354b286017d92535da7134eb9b79e397e349e9eee8610fd4af72d072a637fa`
- `tests/Sasd.FinanceControl.Domain.Tests/SupplierTests.cs` — `56a38c6f82417a88d608ce38f8b2c97a9ef884403af52851bad8f2607fb97dbe`
