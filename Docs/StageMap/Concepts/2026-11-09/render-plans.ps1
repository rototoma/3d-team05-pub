param([string]$OutputDirectory = $PSScriptRoot)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
if (-not (Test-Path -LiteralPath $OutputDirectory)) { New-Item -ItemType Directory -Path $OutputDirectory | Out-Null }
$script:Scale = 9.6
$script:OriginX = 80 + 58 * $script:Scale
$script:OriginY = 150 + 58 * $script:Scale
function Color([string]$hex) { [Drawing.ColorTranslator]::FromHtml($hex) }
function Brush([string]$hex) { [Drawing.SolidBrush]::new((Color $hex)) }
function Pen([string]$hex, [single]$width = 2) { [Drawing.Pen]::new((Color $hex), $width) }
function Pt([double]$x,[double]$z) { [Drawing.PointF]::new([single]($script:OriginX+$x*$script:Scale),[single]($script:OriginY-$z*$script:Scale)) }
function Font([single]$size,[bool]$bold=$false) { [Drawing.Font]::new('맑은 고딕',$size, $(if($bold){[Drawing.FontStyle]::Bold}else{[Drawing.FontStyle]::Regular}),[Drawing.GraphicsUnit]::Pixel) }
function Text([string]$text,[single]$x,[single]$y,[single]$size=22,[string]$color='#223D35',[bool]$bold=$false) {
    $f=Font $size $bold; $b=Brush $color; $script:G.DrawString($text,$f,$b,$x,$y); $f.Dispose(); $b.Dispose()
}
function Center([string]$text,[double]$x,[double]$z,[single]$size=21,[string]$color='#223D35',[bool]$bold=$false) {
    $f=Font $size $bold; $b=Brush $color; $p=Pt $x $z; $s=$script:G.MeasureString($text,$f); $script:G.DrawString($text,$f,$b,[single]($p.X-$s.Width/2),[single]($p.Y-$s.Height/2)); $f.Dispose();$b.Dispose()
}
function WorldRect([double]$cx,[double]$cz,[double]$w,[double]$h,[string]$fill,[string]$stroke='',[single]$line=2) {
    $p=Pt ($cx-$w/2) ($cz+$h/2); $b=Brush $fill; $script:G.FillRectangle($b,$p.X,$p.Y,[single]($w*$script:Scale),[single]($h*$script:Scale));$b.Dispose()
    if($stroke){$pen=Pen $stroke $line;$script:G.DrawRectangle($pen,$p.X,$p.Y,[single]($w*$script:Scale),[single]($h*$script:Scale));$pen.Dispose()}
}
function Circle([double]$x,[double]$z,[double]$r,[string]$fill,[string]$stroke='',[bool]$dashed=$false) {
    $p=Pt ($x-$r) ($z+$r);$d=[single](2*$r*$script:Scale)
    if($fill){$b=Brush $fill;$script:G.FillEllipse($b,$p.X,$p.Y,$d,$d);$b.Dispose()}
    if($stroke){$pen=Pen $stroke 2.3;if($dashed){$pen.DashStyle=[Drawing.Drawing2D.DashStyle]::Dash};$script:G.DrawEllipse($pen,$p.X,$p.Y,$d,$d);$pen.Dispose()}
}
function Polyline($points,[string]$color,[double]$width,[bool]$close=$false,[bool]$dash=$false) {
    $pts=[Collections.Generic.List[Drawing.PointF]]::new();foreach($p in $points){$pts.Add((Pt $p[0] $p[1]))};if($close){$pts.Add($pts[0])}
    $pen=Pen $color ([single]($width*$script:Scale));$pen.LineJoin=[Drawing.Drawing2D.LineJoin]::Round;$pen.StartCap=[Drawing.Drawing2D.LineCap]::Round;$pen.EndCap=[Drawing.Drawing2D.LineCap]::Round
    if($dash){$pen.DashStyle=[Drawing.Drawing2D.DashStyle]::Dash};$script:G.DrawLines($pen,$pts.ToArray());$pen.Dispose()
}
function Arrow([double]$x1,[double]$z1,[double]$x2,[double]$z2,[string]$color='#885A2C') {
    $pen=Pen $color 3.3;$cap=[Drawing.Drawing2D.AdjustableArrowCap]::new(4,5);$pen.CustomEndCap=$cap;$script:G.DrawLine($pen,(Pt $x1 $z1),(Pt $x2 $z2));$pen.Dispose();$cap.Dispose()
}
function Plateau([string]$id,[double]$x,[double]$z,[double]$w=12,[double]$d=12,[double]$height=2,$dirs=@('E','N'),[double]$run=8,[double]$rampWidth=6) {
    @{id=$id;x=$x;z=$z;w=$w;d=$d;height=$height;dirs=$dirs;run=$run;rampWidth=$rampWidth}
}
$a=@{
    key='a';title='A안 · 열린 순환형';subtitle='중앙 전투 공간 + 6개 낮은 고원 / 초기 제작 권장안';start=@(0,-30);guardian=@(0,22,10);landmark=@(0,37)
    plateaus=@((Plateau 'P1' -27 27 12 12 2.5 @('E','N') 10),(Plateau 'P2' 27 27 12 12 2.5 @('W','N') 10),(Plateau 'P3' -32 0 12 12 2 @('E','N') 8),(Plateau 'P4' 32 0 12 12 2 @('W','N') 8),(Plateau 'P5' -26 -27 12 12 2 @('E','S') 8),(Plateau 'P6' 26 -27 12 12 2 @('W','S') 8))
    routes=,@(@(-12,-18),@(0,-20),@(12,-18),@(13,0),@(13,10),@(0,12),@(-13,10),@(-13,0))
    routeWidth=8;bridges=@(@(-13,-8),@(13,-8));crystals=@(@(-10,16),@(21,-13),@(-21,-13));altars=@(@(-10,-17),@(10,33));fog=@(-37,13)
    notes=@('권장 이유','넓은 평지에서 이동·전투를 먼저 검증','중앙을 돌아 도는 8m 기준 순환 동선','고원 6개 모두 별도 경사로 2개','낮은 다리 2개는 연결·충돌 검증용','수호자 검증용 평지: 반경 10m','','높이와 경사로','P1·P2  +2.5m / 길이 10m','P3~P6  +2.0m / 길이 8m','경사로 폭 6m / 기울기 약 14°','','초기 가정','각 고원 상부 12×12m','다리 폭 6m · 길이 8m','다리 양끝은 바닥과 연속 연결','나무·바위는 중앙과 시작부 제외')
}
$b=@{
    key='b';title='B안 · 비대칭 고원형';subtitle='서북측 큰 고원 + 굽은 동선 / 지형 변화 비교안';start=@(-30,-8);guardian=@(15,12,7);landmark=@(-25,35)
    plateaus=@((Plateau 'P1' -24 22 16 14 4 @('E','S') 16 8),(Plateau 'P2' 26 27 12 12 2 @('W','N') 8),(Plateau 'P3' 29 0 12 12 2 @('W','S') 8),(Plateau 'P4' -28 -25 12 12 2 @('E','S') 8),(Plateau 'P5' 0 -30 12 10 2 @('W','N') 8),(Plateau 'P6' 27 -27 12 12 2 @('W','S') 8))
    routes=@(@(@(-10,0),@(-8,12),@(7,17),@(16,12),@(18,0),@(8,-12),@(-6,-14)),@(@(-10,-8),@(-18,-14),@(-14,-23),@(0,-18),@(16,-18),@(18,-9),@(8,-8)))
    routeWidth=6;bridges=@(@(-16,-12),@(16,-10));crystals=@(@(11,0),@(-8,-15),@(11,32));altars=@(@(33,14),@(-11,-36));fog=@(-37,12)
    notes=@('비교 포인트','큰 고원이 동선과 시야를 비대칭화','주 이동 띠 폭 6m 기준','고원 6개 모두 별도 경사로 2개','고원 입구·굽은 길의 추적 검증 필요','수호자 검증용 평지: 반경 7m','','높이와 경사로','P1  +4.0m / 길이 16m / 폭 8m','P2~P6  +2.0m / 길이 8m / 폭 6m','경사로 기울기 약 14°','','비교 시 확인','P1 상부 16×14m','전투 시야와 카메라 가림 증가 가능','큰 수호자의 회전 공간 우선 확인','A안과 동일한 중앙 보호 반경 유지')
}
$rocks=@(@(-38,28),@(-39,-15),@(-39,-34),@(39,27),@(40,-16),@(39,-34),@(-8,39),@(16,39),@(-10,-40),@(10,-40))
function Get-Ramp($p,$dir){
    $x=$p.x;$z=$p.z;$w=$p.rampWidth;$d=$p.run;$sx=$x;$sz=$z;$ex=$x;$ez=$z
    switch($dir){'E'{$sx=$x+$p.w/2;$ex=$sx+$p.run;$x=($sx+$ex)/2;$w=$p.run;$d=$p.rampWidth};'W'{$sx=$x-$p.w/2;$ex=$sx-$p.run;$x=($sx+$ex)/2;$w=$p.run;$d=$p.rampWidth};'N'{$sz=$z+$p.d/2;$ez=$sz+$p.run;$z=($sz+$ez)/2};'S'{$sz=$z-$p.d/2;$ez=$sz-$p.run;$z=($sz+$ez)/2}}
    @{x=$x;z=$z;w=$w;d=$d;sx=$sx;sz=$sz;ex=$ex;ez=$ez}
}
function Check-Clearance($plan){
    foreach($p in $plan.plateaus){
        $rects=@(@{x=$p.x;z=$p.z;w=$p.w;d=$p.d})
        foreach($dir in $p.dirs){$rects+=Get-Ramp $p $dir}
        foreach($r in $rects){foreach($zone in @(@{name='portal';x=0;z=0;r=8},@{name='start';x=$plan.start[0];z=$plan.start[1];r=6})){
            $dx=[Math]::Max([Math]::Abs($zone.x-$r.x)-$r.w/2,0);$dz=[Math]::Max([Math]::Abs($zone.z-$r.z)-$r.d/2,0)
            if([Math]::Sqrt($dx*$dx+$dz*$dz) -lt $zone.r){throw "$($plan.key) $($p.id) overlaps $($zone.name)"}
        }
        foreach($corner in @(@(($r.x-$r.w/2),($r.z-$r.d/2)),@(($r.x+$r.w/2),($r.z+$r.d/2)),@(($r.x-$r.w/2),($r.z+$r.d/2)),@(($r.x+$r.w/2),($r.z-$r.d/2)))){
            if([Math]::Abs($corner[0])-gt46 -or [Math]::Abs($corner[1])-gt46 -or ([Math]::Abs($corner[0])+[Math]::Abs($corner[1]))-gt80){throw "$($plan.key) ramp/plateau outside boundary"}
        }}
    }
}
foreach($plan in @($a,$b)){
    Check-Clearance $plan
    $bitmap=[Drawing.Bitmap]::new(1780,1400);$script:G=[Drawing.Graphics]::FromImage($bitmap);$script:G.SmoothingMode=[Drawing.Drawing2D.SmoothingMode]::AntiAlias;$script:G.TextRenderingHint=[Drawing.Text.TextRenderingHint]::AntiAliasGridFit;$script:G.Clear((Color '#F4F2E9'))
    Text '제1구역 · 잠든 숲' 65 26 38 '#203A32' $true;Text $plan.title 1240 34 31 '#203A32' $true;Text $plan.subtitle 68 83 23 '#556C60'
    WorldRect 0 0 116 116 '#C5D0C0'
    $boundary=@(@(-34,-46),@(34,-46),@(46,-34),@(46,34),@(34,46),@(-34,46),@(-46,34),@(-46,-34))
    $points=[Collections.Generic.List[Drawing.PointF]]::new();foreach($v in $boundary){$points.Add((Pt $v[0] $v[1]))};$brush=Brush '#DAE2CE';$script:G.FillPolygon($brush,$points.ToArray());$brush.Dispose()
    $grid=Pen '#CAD3BE' 1
    foreach($i in -40,-30,-20,-10,0,10,20,30,40){$script:G.DrawLine($grid,(Pt $i -46),(Pt $i 46));$script:G.DrawLine($grid,(Pt -46 $i),(Pt 46 $i));Center "$i" $i -49 16 '#6F7F70'};$grid.Dispose()
    $rng=[Random]::new(504)
    for($i=0;$i-lt180;$i++){$x=$rng.NextDouble()*110-55;$z=$rng.NextDouble()*110-55;if([Math]::Abs($x)-le47 -and [Math]::Abs($z)-le47 -and ([Math]::Abs($x)+[Math]::Abs($z))-le82){continue};Circle $x $z (1.1+$rng.NextDouble()*1.2) '#547361' '#486555'}
    foreach($route in $plan.routes){Polyline $route '#B3C7A9' $plan.routeWidth $true;Polyline $route '#7C9B7D' 0.15 $true $true}
    Circle $plan.guardian[0] $plan.guardian[1] $plan.guardian[2] '#CFDDD0' '#587E73' $true
    Center '수호자 평지' $plan.guardian[0] ($plan.guardian[1]+0.7) 19 '#3D665A' $true;Center ('R '+$plan.guardian[2]+'m') $plan.guardian[0] ($plan.guardian[1]-1.9) 17 '#3D665A'
    foreach($p in $plan.plateaus){
        foreach($dir in $p.dirs){$r=Get-Ramp $p $dir;WorldRect $r.x $r.z $r.w $r.d '#DCC89F' '#B39864';Arrow $r.ex $r.ez $r.sx $r.sz}
        WorldRect $p.x $p.z $p.w $p.d '#92AD85' '#54754F' 3
        WorldRect $p.x $p.z ($p.w-1) ($p.d-1) '#A9C095' '#6D8D61' 1
        Center $p.id $p.x ($p.z+1.5) 23 '#26472F' $true;Center ('+'+$p.height+'m') $p.x ($p.z-1.6) 21 '#26472F'
    }
    foreach($bridge in $plan.bridges){WorldRect $bridge[0] $bridge[1] 6 8 '#A28059' '#5D503E' 3;for($j=-3;$j-le3;$j++){Polyline @(@(($bridge[0]-2.8),($bridge[1]+$j)),@(($bridge[0]+2.8),($bridge[1]+$j))) '#D7B78D' 0.12};Center '다리' $bridge[0] $bridge[1] 17 '#FCF6E8' $true}
    foreach($rock in $rocks){Circle $rock[0] $rock[1] 1.8 '#8B9487' '#626D63'}
    Circle $plan.fog[0] $plan.fog[1] 5 '#BCB6CA' '#81788F' $true;Center '암흑 안개' $plan.fog[0] $plan.fog[1] 16 '#594D69'
    foreach($c in $plan.crystals){Circle $c[0] $c[1] 1 '#E3BF57' '#94752B';Center 'C' $c[0] $c[1] 16 '#4E421C' $true}
    foreach($altar in $plan.altars){Circle $altar[0] $altar[1] 1.4 '#79AFA2' '#3A6C62';Center 'A' $altar[0] $altar[1] 17 '#F7FAF5' $true}
    Circle $plan.landmark[0] $plan.landmark[1] 3 '#54785D' '#36553D';Circle ($plan.landmark[0]-1.5) ($plan.landmark[1]+1) 1.4 '#6C8E68';Center '고목' $plan.landmark[0] ($plan.landmark[1]-0.7) 17 '#F2F5E9' $true
    Circle 0 0 8 '#F4EAC8' '#A98B49' $true;Center '중앙 공터' 0 2.4 22 '#735F32' $true;Center 'R 8m' 0 -0.4 24 '#735F32' $true;Center '포탈 생성 예정' 0 -3.0 16 '#735F32'
    Circle $plan.start[0] $plan.start[1] 6 '#D8E7ED' '#517D91' $true;Center 'START' $plan.start[0] ($plan.start[1]+1) 21 '#335D72' $true;Center 'R 6m' $plan.start[0] ($plan.start[1]-1.7) 18 '#335D72';Arrow $plan.start[0] ($plan.start[1]+3) ($plan.start[0]+(0-$plan.start[0])*0.12) ($plan.start[1]+(0-$plan.start[1])*0.25) '#426E85'
    Polyline $boundary '#B77949' 0.35 $true
    Polyline @(@(-46,51),@(46,51)) '#697B6A' 0.15;Polyline @(@(-46,50),@(-46,52)) '#697B6A' 0.15;Polyline @(@(46,50),@(46,52)) '#697B6A' 0.15;Center '92m · 이동 영역 최대 폭' 0 53.5 21 '#526B57'
    Text 'N' 1164 178 24 '#385745' $true;Arrow 56 46 56 52 '#385745';Center '10m GRID / X-Z' -33 -55 17 '#526B57'
    $y=158
    foreach($line in $plan.notes){if($line-eq''){$y+=15;continue};$strong=$line-in@('권장 이유','비교 포인트','높이와 경사로','초기 가정','비교 시 확인');Text $line 1240 $y $(if($strong){25}else{21}) $(if($strong){'#27493C'}else{'#52665B'}) $strong;$y+=36}
    $y+=20;Text '공통 보호 구역' 1240 $y 25 '#27493C' $true;$y+=43
    foreach($line in @('중앙 반경 8m: 장애물 배치 제외','시작 반경 6m: 장애물 배치 제외','경계 바깥: 장식 산맥·숲, 진입 불가','C 빛 수정 3 / A 회복 제단 2','암흑 안개 1 / 바위 장애물 10','스폰은 플레이어 위치와 경로로 결정')){Text $line 1240 $y 20 '#52665B';$y+=34}
    Text '거리 기준' 1240 1168 21 '#27493C' $true;Polyline @(@(63,-55),@(83,-55)) '#405D4B' 0.35;Center '20m' 73 -52.5 18 '#405D4B'
    Text '설계 초안 v0.1 · 모든 높이·폭은 제안값 · 좌표 기준: 중앙 (0,0), 위쪽 +Z' 65 1300 21 '#56695D'
    Text '평면도는 배치 기준 / 조감도는 분위기 참고 / 실제 통행·카메라·NavMesh는 Unity에서 검증' 65 1337 21 '#56695D'
    $file=Join-Path $OutputDirectory ('sleeping-woods-plan-'+$plan.key+'.png');$bitmap.Save($file,[Drawing.Imaging.ImageFormat]::Png);$script:G.Dispose();$bitmap.Dispose();Write-Output $file
}
Write-Output 'Geometry checks passed: all plateaus/ramps inside boundary and outside portal/start clear zones.'
