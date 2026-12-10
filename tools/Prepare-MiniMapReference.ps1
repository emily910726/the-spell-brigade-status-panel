param(
 [Parameter(Mandatory=$true)][string]$GameDirectory,
 [Parameter(Mandatory=$true)][string]$InputDll,
 [Parameter(Mandatory=$true)][string]$OutputDll,
 [switch]$ForCompilation
)
$ErrorActionPreference='Stop'
if((Get-FileHash -LiteralPath $InputDll).Hash -ne 'E4EC706400D063510E7A382EE042C9EF30C3E8FC04B4A5F106A74146E4975AEC'){throw 'Expected the original local.minimap 0.2.2 DLL from commit 9952393.'}
Add-Type -Path (Join-Path $GameDirectory 'BepInEx\core\Mono.Cecil.dll')
$a=[Mono.Cecil.AssemblyDefinition]::ReadAssembly($InputDll)
foreach($type in $a.MainModule.Types|Where-Object Name -in @('Radar','Mark','Kind','Plugin')){
 $type.IsPublic=$true
 foreach($field in $type.Fields){$field.IsPublic=$true}
}
$kind=$a.MainModule.Types|Where-Object Name -eq Kind
$xp=[Mono.Cecil.FieldDefinition]::new('Experience',([Mono.Cecil.FieldAttributes]::Public -bor [Mono.Cecil.FieldAttributes]::Static -bor [Mono.Cecil.FieldAttributes]::Literal -bor [Mono.Cecil.FieldAttributes]::HasDefault),$kind)
$xp.Constant=10;$kind.Fields.Add($xp)
if($ForCompilation){
 # The upstream plugin references runtime implementation assemblies. Normalize its compile-only facade.
 $runtime=[Mono.Cecil.AssemblyNameReference]::Parse('System.Runtime, Version=6.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a')
 $collections=[Mono.Cecil.AssemblyNameReference]::Parse('System.Collections, Version=6.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a')
 $a.MainModule.AssemblyReferences.Add($runtime);$a.MainModule.AssemblyReferences.Add($collections)
 foreach($type in $a.MainModule.GetTypeReferences()){
  if($type.Scope.Name -eq 'System.Private.CoreLib'){
   if($type.Namespace -eq 'System.Collections.Generic'){$type.Scope=$collections}else{$type.Scope=$runtime}
  }
 }
}
$a.Write($OutputDll);$a.Dispose()
