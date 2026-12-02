# ARMOR RUSH — опис верстки (Figma hQyYYpibeteMZupj24EZd5)

Відновлено зі скриптів, якими екрани зібрані. Кадр 1179x2556, (0,0) — лівий верх, x,y — лівий верхній кут.
Локальних експортів PNG немає. Скриншоти-референси стилю:
`F:\Skills\41-figma-generator\Data Based\Data Based\Vlad's game\Block Out\` (SCREENS.md + jpg).

## Шрифт і об'єм
- Nunito Black (Google Fonts) для всіх текстів. Текст: білий, outline #1A1460 6px назовні, тверда тінь y=6.
- Обʼємний елемент: вертикальний градієнт top→bottom, stroke edge (inside) 6px, тверда тінь-«губа» y=8..14,
  inner shadow білий 40% y=9.

## Палітра (top, bottom, edge/lip, outline тексту)
- Green #68E239 #34C739 #1E8A1E #0E6A12
- Blue #43C9FC #1BA2FC #0B6FD0 #0A4FA8
- Yellow #FFE14A #F7B500 #C47A00 #7A3E00
- Red #FF5A68 #D10111 #8A0010 #6A000C
- Фон екрана #3A3287→#26235C. Dim #07071A 82%.
- Popup: #4A46E6→#3833D0, edge #1A20C8 26px, lip #0A0A6A 20, radius 90, soft shadow y18 blur28 40%.
- Inner: radial #4A4AF0→#2525BB, edge #2A24A8, radius 60.
- Ribbon: #FFE14A→#FDC41C, edge #E59A12, lip #B86E08, 808x190 r60; текст 92 #5A2410, білий outline 8.
- Прогрес-бар: трек #17134A, stroke #FFD43A 6, заливка з inset 10; зелена #8CFF4A→#34C739.

## Компоненти
- Button: 600x180 r46, текст 72 (розмір інстансів нижче).
- CoinPlate 340x130: plate (50,18) 286x94 r47 #4E6CFF→#2A3FE0; число 54; монета-коло 130 #FFE14A→#F59A00 з шестернею.
- RoundButton 170x170, #5B6BFF→#3340D8, edge #1A20A8 8, іконка 96.
- Close 150x150, #F03244→#D10111, білий stroke 9, білий X.
- SafeArea y0 h118 (білий 8%), AdsBanner y2380 h176 (чорний 40%) — службові, у гру не переносити.

## Арт (ключі: car, zombie, coins, logo — 1024x1024; road — 768x1792)

## Екрани
### loading_screen
Фон radial #4416E6→#1E1188; напівпрозорі шестерні #8F7BFF (opacity .13–.2, 150–330px) по краях.
logo (139,260) 900x900; glow ellipse (190,1420) 800x320 #6AA8FF 40% blur120; car (239,1030) 700x700;
«Loading..» 84, y1850, по центру; bar_track (82,2004) 1014x134, #0E1238, stroke 18 градієнт #FFE14A→#F79A00;
bar_fill inset 22, h90, #8CFF2A→#2FD000.

### main_menu_screen
road на весь кадр (FILL) + віньєтка #26235C 25%. car (189,880) 800. CoinPlate (60,170) «1 250»; Settings (960,150).
logo (239,260) 700. Картки GARAGE (70,1620) і DAILY (769,1620) 340x300 r56 (сині #57B8FF→#2166D8 / помаранчеві
#FFB04A→#E0621A), іконка 150 на (95,18), кнопка (24,180) 292x100 текст 48 (Blue / Yellow).
PlayBase (219,2060) 740x236 r70 #3C7BFF→#2A3FE0; Green «LEVEL 3» (256,2048) 667x216 текст 108;
пігулка HARD (437,1978) 304x84 #B35BFF→#8A24E8.

### gameplay_screen (3D, камера позаду машини; road і car — лише плейсхолдер сцени Unity)
Pause (50,170); CoinPlate (800,190); TimePlaque (429,150) 320x260 r60 #2E2A8C→#1B1860 edge #4A46E6: «TIME» 50 y22,
число 130 y68. Бар safe zone (150,470) 880x76, текст «SAFE ZONE 62%» 40. HP ворога 160x28, червоний #F03244.
Урон «-20» 72 #FFD43A. Armor panel (90,2130) 1000x200 r56: «ARMOR» 54 (50,22), «112 / 150» справа,
бар (46,106) 908x62. Підказка «Drag to aim the turret» 48, y2048. car (239,1390) 700.

### setting_popup (пауза) = gameplay + dim
Popup (56,640) 1067x1230, ribbon «PAUSED» (185,-96 від popup), Close (980,-40).
Inner (70,150) 927x680. Рядки Sound/Music/Haptic (40,60+i*200) 847x160 r44 #4FC0FF→#2A86F0; назва 66 x175;
toggle (575,24) 234x112: on #7CF04A→#2CB52C, off #2A2AA0→#1C1C7A; knob 92.
Blue HOME (90,900) 410x180 текст 68; Green CONTINUE (567,900) 410x180 текст 62; «Version 0.1.0» 40, y1135.

### win_overlay = gameplay + dim
CoinPlate (60,170); конфеті 30x80; «YOU WIN!» 190, y560, градієнт #FFE34A→#FF8A1A, outline #5B1FA8 18;
coins (230,800) 720; «+90» 150 y1450 outline #8A2A08; Blue «AD CLAIM X2» (264,1730) 650x200 текст 72;
Green «LEVEL 4» (264,2040) 650x200 текст 86; пігулка SUPER HARD (390,1985) 400, червона.

### out_of_armor_popup = gameplay + dim
CoinPlate (60,170). Popup (56,620) h1360, ribbon «WRECKED!». Inner (70,150) h730: zombie (264,20) 400;
«You survived 22 / 30 s» 58 y445; бар (110,550) 707x70 жовтий; «So close to the safe zone!» 44 #7CFF4A y645.
Blue «AD REVIVE» (233,930) 600x180; Green «RETRY» (233,1145) 600x160.

### garage_screen
Header (0,0) 1179x400 #4E6CFF→#2A3FE0; «GARAGE» 80 y230; CoinPlate (50,210); Close (980,205).
glow (140,420) 900x640; pedestal ellipse (210,900) 760x200 #6A66F0→#2A2698; car (270,430) 640.
4 рядки (50,1190+i*292) 1079x260 r56: tile (36,40) 176 r42; назва 52 (245,24); значення 38 #7CFF4A (245,100);
бар (245,170) 440x52; Green-ціна (735,55) 306x140 текст 60.
Turret Damage 20>25, 300, red, 40% · Fire Rate 0.30s>0.27s, 450, yellow, 30% ·
Armor 150>175, 250, green, 55% · Coin Bonus x1.0>x1.1, 600, purple #C77BFF→#8A24E8, 15%.

## Вигадане
Назва ARMOR RUSH, ціни, апгрейди, складності, revive/реклама.
