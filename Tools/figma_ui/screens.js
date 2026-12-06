// New ARMOR RUSH screens: meta, retention and monetization.
// "ref" says which games the layout idea comes from.
'use strict';

const k = require('./kit');
const { W, PAL, INK, NAVY_TEXT, hazard, rivet, cut, poly, box, oval, img, icon, group, text, plain, vol, button, plate, closeButton, roundButton, redDot,
  sideCard, dim, popup, progress, pill, seal, reward, serviceLayers, flatBg, roadBg, header, navBar } = k;

const screen = (name, ref, ...kids) => ({ name, ref, kids: group(name, ...kids, serviceLayers()).kids });

// ---------------------------------------------------------------- main menu v2
const mainMenu = () => screen('main_menu_v2', 'Royal Match (bottom tabs), Block Out (side offers), Gem Saga (task badge)',
  roadBg(0.15),
  plate(34, 140, '1 250', 'coin', { plus: true }),
  plate(450, 140, '35', 'gem', { plus: true, w: 250 }),
  roundButton(985, 138, 'wrench'),
  img('logo', 309, 250, 560, 560),
  img('car', 214, 790, 750, 750),
  sideCard(40, 400, 'noAds', 'NO ADS', 'orange'),
  sideCard(40, 660, 'chestRed', 'OFFER', 'purple', { dot: '1' }),
  sideCard(40, 920, 'safe', 'WAR CHEST', 'indigo'),
  sideCard(949, 400, 'calendar', 'DAILY', 'orange', { dot: '!' }),
  sideCard(949, 660, 'wheel', 'SPIN', 'purple', { dot: '!' }),
  sideCard(949, 920, 'tasks', 'TASKS', 'indigo', { dot: '2' }),
  group('win chest',
    vol(150, 1540, 880, 170, 'navy', { r: 54 }),
    icon('chestGold', 160, 1505, 200),
    text('WIN CHEST', 370, 1560, 460, 46, { align: 'left' }),
    progress(370, 1630, 620, 56, 0.6, 'yellow', '3 / 5'),
  ),
  group('play',
    vol(214, 1796, 751, 232, ['#8E9CBC', '#465273', '#171C2E'], { cut: 70, lip: 20, gloss: false }),
    vol(240, 1818, 699, 184, 'green', { cut: 52, lip: 8 }),
    hazard(300, 1830, 56, 160, { step: 60 }), hazard(823, 1830, 56, 160, { step: 60 }),
    text('LEVEL 12', 256, 1843, 667, 100, { outline: PAL.green[3], ow: 10 }),
    pill(437, 1750, 304, 80, 'red', 'HARD', 44),
  ),
  navBar('BATTLE'),
);

// ---------------------------------------------------------------- shop
const coinPack = (x, y, amount, price, o = {}) => group(`pack ${amount}`,
  vol(x, y, 333, 420, 'blue', { r: 50 }),
  box(x + 22, y + 22, 289, 260, { r: 36, fill: { radial: ['#4A6C8C', '#18233C'] } }),
  o.gem ? icon('gem', x + 76, y + 50, 180) : img('coins', x + 56, y + 28, 220, 220),
  text(amount, x, y + 214, 333, 58),
  button(x + 24, y + 300, 285, 96, 'green', price, 46),
  o.tag ? pill(x + 46, y - 28, 240, 58, 'red', o.tag, 30) : null,
);

const shop = () => screen('shop_screen', 'Math Solitaire (offer stack, 1+1 seals), Block Out (No Ads bundles)',
  flatBg(),
  header('SHOP'),
  group('starter bundle',
    vol(40, 450, 1099, 440, 'purple', { r: 60 }),
    text('STARTER BUNDLE', 80, 478, 700, 60, { align: 'left' }),
    box(70, 568, 1039, 196, { r: 40, fill: '#241260', a: 0.55 }),
    reward(110, 584, 164, 'coins', '5000'), reward(310, 584, 164, 'gem', '80'),
    reward(510, 584, 164, 'chestGold', 'x2'), reward(710, 584, 164, 'noAds', '24h'), reward(910, 584, 164, 'rocket', 'x5'),
    pill(80, 790, 330, 70, 'navy', 'ONE TIME ONLY', 32),
    button(700, 776, 400, 98, 'green', '$ 2.99', 54),
    seal(935, 410, 190, '-80%'),
  ),
  group('no ads',
    vol(40, 920, 1099, 220, 'orange', { r: 56 }),
    icon('noAds', 76, 948, 164),
    text('NO ADS', 280, 952, 460, 62, { align: 'left' }),
    plain('Removes banner and pop-up ads\nReward videos stay optional', 282, 1034, 460, 29, '#FFE9DA', { align: 'left' }),
    button(760, 970, 340, 112, 'green', '$ 4.99', 52),
  ),
  group('free coins',
    vol(40, 1170, 1099, 170, 'navy', { r: 50 }),
    img('coins', 70, 1180, 150, 150),
    text('FREE +100', 250, 1215, 440, 56, { align: 'left' }),
    button(760, 1200, 340, 100, 'blue', 'WATCH', 48, { icon: 'playAd' }),
  ),
  text('COINS', 0, 1378, W, 62, { color: '#FFE14A', outline: '#7A3E00' }),
  coinPack(60, 1480, '2 000', '$ 0.99'),
  coinPack(423, 1480, '12 000', '$ 4.99', { tag: 'POPULAR' }),
  coinPack(786, 1480, '30 000', '$ 9.99', { tag: 'BEST VALUE' }),
  text('GEMS', 0, 1938, W, 62, { color: '#C9AEFF', outline: '#241260' }),
  [['80', '$ 1.99'], ['500', '$ 9.99'], ['1 200', '$ 19.99']].map(([a, p], i) => group(`gems ${a}`,
    vol(60 + i * 363, 2040, 333, 320, 'indigo', { r: 46 }),
    icon(`gems${i + 1}`, 101 + i * 363, 2047, 250, 122),
    text(a, 60 + i * 363, 2158, 333, 52),
    button(84 + i * 363, 2232, 285, 96, 'green', p, 46),
  )),
);

// ---------------------------------------------------------------- starter offer
const starterOffer = () => screen('starter_offer_popup', 'Math Solitaire (Welcome Offer), Royal Match (timed bundle)',
  roadBg(0.2), dim(),
  popup(540, 1480, 'STARTER PACK', { size: 76 }),
  icon('rays', 139, 640, 900, 900, { a: 0.16 }),
  img('car', 279, 690, 620, 620),
  icon('chestRed', 760, 1090, 260),
  seal(120, 740, 250, '-80%'),
  pill(364, 1300, 450, 82, 'red', 'ENDS IN 23:59:10', 36),
  reward(160, 1430, 195, 'coins', '5000'), reward(380, 1430, 195, 'gem', '80'),
  reward(600, 1430, 195, 'chestGold', 'x2'), reward(820, 1430, 195, 'rocket', 'x5'),
  plain('$ 14.99', 0, 1670, W, 50, '#AEB9D4'),
  box(486, 1702, 206, 7, { r: 3, fill: '#FF5A68' }),
  button(264, 1750, 650, 180, 'green', '$ 2.99', 88),
);

// ---------------------------------------------------------------- no ads
const noAds = () => screen('no_ads_popup', 'Block Out (Remove Ads popup)',
  roadBg(0.2), dim(),
  popup(600, 1400, 'REMOVE ADS', { size: 80 }),
  box(150, 780, 879, 430, { r: 50, fill: ['#4C587E', '#323B5A'], stroke: { c: '#8794B8', w: 6 } }),
  icon('rays', 340, 745, 500, 500, { a: 0.25 }),
  icon('noAds', 415, 820, 350),
  [['noAds', 'No pop-up ads'], ['noBanner', 'No banner ads'], ['playAd', 'Reward videos stay optional']].map(([ic, line], i) => group(line,
    box(150, 1250 + i * 140, 879, 118, { r: 36, fill: '#3A4566' }),
    icon(ic, 180, 1263 + i * 140, 92),
    text(line, 300, 1280 + i * 140, 700, 42, { align: 'left' }),
  )),
  button(289, 1700, 600, 170, 'green', '$ 4.99', 84),
  plain('Restore purchases', 0, 1900, W, 34, '#AEB9D4'),
);

// ---------------------------------------------------------------- daily reward
const day = (x, y, n, ic, amount, state, w = 276) => group(`day ${n}`,
  vol(x, y, w, 300, state === 'today' ? 'yellow' : state === 'done' ? 'grey' : 'blue', { r: 44 }),
  text(`DAY ${n}`, x, y + 18, w, 40),
  ic === 'coins' ? img('coins', x + (w - 170) / 2, y + 70, 170, 170) : icon(ic, x + (w - 150) / 2, y + 80, 150),
  text(amount, x, y + 226, w, 46),
  state === 'done' ? icon('check', x + w - 92, y + 56, 88) : null,
);

const daily = () => screen('daily_reward_popup', 'Block Out (daily streak), Math Solitaire (7-day calendar)',
  roadBg(0.2), dim(),
  popup(430, 1700, 'DAILY GIFT'),
  text('Come back every day - day 7 is huge!', 0, 610, W, 38, { color: '#5FF0E0' }),
  day(145, 690, 1, 'coins', '50', 'done'), day(451, 690, 2, 'coins', '75', 'done'), day(757, 690, 3, 'gem', '5', 'today'),
  day(145, 1020, 4, 'coins', '125', 'next'), day(451, 1020, 5, 'chestBlue', 'CHEST', 'next'), day(757, 1020, 6, 'gem', '15', 'next'),
  group('day 7',
    vol(145, 1350, 888, 300, 'purple', { r: 50 }),
    icon('rays', 180, 1330, 340, 340, { a: 0.3 }),
    icon('chestPink', 215, 1365, 270),
    text('DAY 7', 520, 1400, 460, 66),
    text('MEGA CHEST', 520, 1500, 460, 58, { color: '#FFE14A', outline: '#7A3E00' }),
  ),
  button(264, 1720, 650, 160, 'green', 'CLAIM', 80),
  button(314, 1915, 550, 130, 'blue', 'CLAIM X2', 56, { icon: 'playAd' }),
);

// ---------------------------------------------------------------- daily tasks
const task = (y, ic, title, cur, max, rewardIcon, amount) => {
  const done = cur >= max;
  return group(title,
    vol(140, y, 899, 232, 'cream', { r: 44, lip: 10 }),
    icon(ic, 166, y + 48, 130),
    plain(title, 320, y + 28, 480, 40, NAVY_TEXT, { align: 'left' }),
    progress(320, y + 98, 440, 52, cur / max, 'green', `${cur} / ${max}`),
    plain('+20 pts', 320, y + 162, 440, 30, '#52607E', { align: 'left' }),
    done ? button(790, y + 62, 224, 108, 'green', 'CLAIM', 40) : reward(826, y + 32, 160, rewardIcon, amount),
  );
};

const tasks = () => screen('daily_tasks_popup', 'Gem Saga / Farm Doku (Daily Task with gift track)',
  roadBg(0.2), dim(),
  popup(400, 1790, 'DAILY TASKS', { size: 78 }),
  box(140, 560, 899, 330, { r: 50, fill: ['#4C587E', '#323B5A'], stroke: { c: '#8794B8', w: 5 } }),
  pill(420, 538, 340, 68, 'navy', 'RESET IN 08:12', 30),
  progress(190, 780, 800, 58, 0.4, 'yellow', '40 / 100 pts'),
  icon('gift', 300, 620, 140), icon('giftBlue', 570, 620, 140), icon('chestGold', 830, 605, 170),
  icon('check', 395, 710, 70),
  task(930, 'skull', 'Destroy 100 zombies', 100, 100, 'coins', '150'),
  task(1190, 'swords', 'Win 3 battles', 2, 3, 'gem', '5'),
  task(1450, 'wrench', 'Upgrade your car', 0, 2, 'coins', '100'),
  task(1710, 'playAd', 'Watch 2 reward videos', 1, 2, 'chestBlue', 'x1'),
  text('New tasks every day', 0, 2050, W, 38, { color: '#AEB9D4' }),
);

// ---------------------------------------------------------------- lucky wheel
const wheel = () => {
  const prizes = [['gem', '50'], ['coins', '100'], ['rocket', 'x3'], ['coins', '300'], ['chestPurple', 'x1'], ['gem', '5'], ['coins', '1000'], ['shield', 'x2']];
  const cx = 589, cy = 1220;
  return screen('lucky_wheel_screen', 'Archero 2 (roulette), Math Solitaire (Daily Fortune)',
    flatBg(),
    plate(40, 140, '1 250', 'coin'),
    closeButton(990, 128),
    text('LUCKY SPIN', 0, 330, W, 128, { color: '#FFE14A', outline: '#6E2600', ow: 14 }),
    text('1 free spin every day', 0, 500, W, 44),
    icon('rays', -31, 600, 1240, 1240, { a: 0.12 }),
    icon('bigWheel', cx - 500, cy - 500, 1000),
    prizes.map(([ic, amount], i) => {
      const a = (i / 8) * 2 * Math.PI - Math.PI / 2;
      const x = cx + Math.cos(a) * 310, y = cy + Math.sin(a) * 310;
      return group(`prize ${i + 1}`,
        ic === 'coins' ? img('coins', x - 72, y - 92, 144, 144) : icon(ic, x - 62, y - 84, 124),
        text(amount, x - 100, y + 30, 200, 46),
      );
    }),
    oval(cx - 108, cy - 98, 216, 216, { fill: '#8A4A00' }),
    oval(cx - 108, cy - 108, 216, 216, { fill: ['#FFE14A', '#F59A00'], stroke: { c: '#FFFFFF', w: 10 } }),
    text('SPIN', cx - 108, cy - 40, 216, 62, { outline: '#7A3E00' }),
    icon('pointer', cx - 80, cy - 585, 160, 190),
    button(264, 1850, 650, 180, 'green', 'SPIN FREE', 76),
    button(264, 2080, 650, 170, 'blue', 'SPIN AGAIN', 62, { icon: 'playAd', sub: '3 left today' }),
  );
};

// ---------------------------------------------------------------- war chest (piggy bank)
const warChest = () => screen('war_chest_popup', 'Math Solitaire (Piggy Bank)',
  flatBg(),
  closeButton(990, 128),
  text('WAR CHEST', 0, 320, W, 124, { color: '#FFE14A', outline: '#7A3E00', ow: 14 }),
  text('Win battles to fill the safe!', 0, 490, W, 48),
  icon('rays', 39, 560, 1100, 1100, { a: 0.18 }),
  img('pedestal', 150, 1280, 880, 380),
  icon('safe', 279, 780, 620),
  img('coins', 100, 1310, 300, 300), img('coins', 790, 1340, 270, 270),
  progress(130, 1700, 919, 92, 0.72, 'yellow', '2 160 / 3 000'),
  img('coin', 70, 1676, 140, 140),
  text('Full safe holds 3 000 coins', 0, 1824, W, 40, { color: '#AEB9D4' }),
  button(264, 1920, 650, 190, 'green', 'BREAK IT  $ 2.99', 60),
  plain('Available from 1 500 coins', 0, 2150, W, 36, '#D5DCEE'),
);

// ---------------------------------------------------------------- in-run skill choice
const skill = (x, color, rarity, ic, title, lines, lv) => group(`skill ${title}`,
  vol(x, 760, 340, 900, color, { r: 54 }),
  box(x + 20, 880, 300, 750, { r: 40, fill: '#141929', a: 0.88 }),
  pill(x + 55, 724, 230, 70, color, rarity, 34),
  text(title, x, 812, 340, 40),
  box(x + 45, 925, 250, 250, { r: 50, fill: ['#FFFFFF', '#D8DCF8'], stroke: { c: PAL[color][1], w: 8 } }),
  icon(ic, x + 68, 948, 204),
  text(lines, x + 10, 1220, 320, 34, { ow: 0, drop: 0 }),
  [0, 1, 2].map((i) => icon('star', x + 68 + i * 70, 1420, 64, 64, { a: i < lv ? 1 : 0.25 })),
  button(x + 45, 1510, 250, 96, color, 'PICK', 46),
);

const skillChoice = () => screen('skill_choice_overlay', 'Archero 2 (choose 1 of 3 skills), Mob Control style perks',
  roadBg(0.1), dim(0.8),
  text('LEVEL UP!', 0, 300, W, 140, { color: '#FFE14A', outline: '#6E2600', ow: 16 }),
  text('Choose one upgrade for this battle', 0, 490, W, 46),
  progress(190, 590, 800, 56, 1, 'blue', 'WAVE 2 / 5'),
  skill(40, 'blue', 'COMMON', 'bolt', 'FAST FIRE', 'Turret shoots\n30% faster', 1),
  skill(420, 'purple', 'EPIC', 'rocket', 'BOMBS', 'Drops a bomb\nevery\n4 seconds', 2),
  skill(800, 'yellow', 'LEGEND', 'swords', 'POWER AMMO', 'Double\ndamage to\nevery zombie', 3),
  button(264, 1770, 650, 150, 'blue', 'REROLL', 66, { icon: 'playAd' }),
  button(264, 1960, 650, 150, 'purple', 'TAKE ALL 3', 62, { icon: 'playAd' }),
);

// ---------------------------------------------------------------- road map
const roadMap = () => {
  const nodes = [[560, 1850, 11, 'done'], [330, 1660, 12, 'now'], [520, 1450, 13, 'lock'], [770, 1290, 14, 'lock'], [610, 1070, 15, 'hard'],
    [340, 920, 16, 'lock'], [480, 710, 17, 'lock']];
  const dots = [];
  for (let i = 0; i < nodes.length - 1; i++) {
    for (let t = 1; t <= 4; t++) {
      const [x1, y1] = nodes[i], [x2, y2] = nodes[i + 1];
      dots.push(oval(x1 + (x2 - x1) * (t / 5) + 62, y1 + (y2 - y1) * (t / 5) + 66, 36, 30, { fill: '#FFD93A', a: 0.75 }));
    }
  }
  return screen('road_map_screen', 'Gem Saga (area unlocks), Royal Match (areas), Block Out (Journey)',
    flatBg(),
    dots,
    nodes.map(([x, y, n, state]) => group(`node ${n}`,
      vol(x, y, 160, 150, state === 'done' ? 'green' : state === 'now' ? 'yellow' : state === 'hard' ? 'red' : 'grey', { r: 70, lip: 18 }),
      text(n, x, y + 34, 160, 66),
      state === 'done' ? [0, 1, 2].map((i) => icon('star', x + 8 + i * 50, y - 44, 52)) : null,
      state === 'lock' ? icon('lock', x + 110, y + 90, 76) : null,
      state === 'hard' ? group('boss', icon('skull', x + 160, y - 20, 120), pill(x + 140, y + 100, 190, 56, 'red', 'BOSS', 30)) : null,
    )),
    img('car', 20, 1640, 310, 310),
    img('zombie', 800, 1560, 300, 300),
    icon('chestBlue', 880, 1000, 200), icon('chestGold', 80, 640, 220),
    box(0, 0, W, 560, { fill: ['#56628A', '#333D5E'] }),
    box(0, 548, W, 12, { fill: INK }),
    hazard(0, 560, W, 26),
    plate(40, 140, '1 250', 'coin', { plus: true }),
    closeButton(990, 128),
    text('ZOMBIE HIGHWAY', 0, 290, W, 74),
    progress(170, 420, 730, 62, 0.55, 'green', 'AREA 2  -  11 / 20'),
    icon('chestPurple', 940, 380, 140),
    button(264, 2150, 650, 180, 'green', 'LEVEL 12', 84),
  );
};

// ---------------------------------------------------------------- leaderboard
const row = (y, rank, name, score, me) => group(`rank ${rank}`,
  vol(50, y, 1079, 150, me ? 'green' : 'cream', { r: 42, lip: 10 }),
  rank <= 3 ? icon(`medal${rank}`, 82, y + 22, 106)
    : text(rank, 70, y + 38, 130, 56, { color: me ? '#FFFFFF' : '#7A3E00', ow: me ? 5 : 0, drop: 0 }),
  icon(`avatar${(rank % 4) + 1}`, 214, y + 12, 124),
  me ? text(name, 360, y + 44, 420, 48, { align: 'left' }) : plain(name, 360, y + 44, 420, 48, NAVY_TEXT, { align: 'left' }),
  box(810, y + 30, 290, 90, { r: 30, fill: '#000000', a: 0.14 }),
  icon('skull', 832, y + 38, 74),
  me ? text(score, 910, y + 44, 180, 46) : plain(score, 910, y + 44, 180, 46, NAVY_TEXT),
);

const winner = (cx, y, avatar, place, name) => group(`podium ${place}`,
  icon(avatar, cx - 80, y, 160),
  icon(`medal${place}`, cx + 34, y + 96, 84),
  text(name, cx - 160, y + 170, 320, 40),
);

const leaderboard = () => screen('leaderboard_screen', 'Block Out (weekly tournament with podium), Math Solitaire (leagues)',
  flatBg(),
  header('WEEKLY LEAGUE', { size: 68, gems: false }),
  pill(389, 440, 400, 74, 'navy', 'ENDS IN 2d 14h', 34),
  img('rays', 139, 330, 900, 900, { a: 0.35 }),
  img('podium', 89, 735, 1000, 460),
  winner(262, 645, 'avatar1', 2, 'Mila'),
  winner(589, 540, 'avatar3', 1, 'Max_UA'),
  winner(916, 685, 'avatar4', 3, 'Taras'),
  [['4', 'Sofi', '870'], ['5', 'RoadKing', '815'], ['6', 'Olena', '760']].map(([r, n, s], i) => row(1210 + i * 165, +r, n, s)),
  row(1700, 7, 'You', '702', true),
  group('promotion line', icon('arrowDown', 190, 1884, 60), text('Top 10 move to Gold League', 0, 1890, W, 38, { color: '#5FF0E0' })),
  row(1970, 8, 'Andrew', '655'),
  button(264, 2160, 650, 180, 'green', 'PLAY', 84),
);

// ---------------------------------------------------------------- season pass
const passRow = (i, free, paid, state) => {
  const y = 870 + i * 250;
  const cell = (x, [ic, amount], locked, color) => group(`cell ${amount}`,
    vol(x, y, 380, 215, color, { r: 44 }),
    cut(x + 82, y + 16, 216, 150, 40, { fill: '#10162C', a: 0.3 }),
    ic === 'coins' ? img('coins', x + 100, y + 4, 180, 180) : icon(ic, x + 124, y + 16, 132),
    text(amount, x, y + 148, 380, 46),
    locked ? icon('lock', x + 290, y + 14, 80) : null,
    !locked && state === 'done' ? icon('check', x + 280, y + 14, 90) : null,
  );
  return group(`tier ${i + 4}`,
    cell(70, free, state === 'next', 'blue'),
    cell(729, paid, true, 'purple'),
    cut(537, y + 55, 104, 100, 32, { fill: state === 'next' ? ['#9AA2B6', '#6C748A'] : ['#FFE14A', '#F59A00'], stroke: { c: '#FFFFFF', w: 7 } }),
    text(i + 4, 539, y + 76, 100, 46, { outline: '#7A3E00' }),
  );
};

const seasonPass = () => screen('season_pass_screen', 'Royal Match (Royal Pass), Archero 2 (season track)',
  flatBg(),
  box(575, 850, 28, 1270, { r: 14, fill: '#FFD43A', a: 0.85 }),
  header('SEASON PASS', { size: 70 }),
  vol(40, 440, 1099, 250, 'purple', { r: 56 }),
  icon('crown', 80, 462, 180),
  text('TIER 5', 290, 478, 380, 62, { align: 'left' }),
  progress(290, 580, 460, 60, 0.35, 'yellow', '70 / 200'),
  button(790, 506, 320, 120, 'green', '$ 5.99', 52),
  pill(70, 740, 380, 76, 'blue', 'FREE', 42),
  pill(729, 740, 380, 76, 'yellow', 'PREMIUM', 42),
  passRow(0, ['coins', '200'], ['gem', '30'], 'done'),
  passRow(1, ['chestBlue', 'x1'], ['chestGold', 'x1'], 'done'),
  passRow(2, ['gem', '5'], ['rocket', 'x5'], 'next'),
  passRow(3, ['coins', '350'], ['coins', '2000'], 'next'),
  passRow(4, ['shield', 'x1'], ['chestPurple', 'x1'], 'next'),
  pill(339, 2160, 500, 88, 'navy', '18 DAYS LEFT', 40),
);

// ---------------------------------------------------------------- chest reward
const chestReward = () => screen('chest_reward_overlay', 'Block Out (chest on a pedestal), Math Solitaire (Rewards!)',
  flatBg(),
  icon('rays', -111, 330, 1400, 1400, { a: 0.75 }),
  k.ribbon('REWARDS!', 360, { size: 100 }),
  img('pedestal', 139, 1080, 900, 388),
  icon('chestOpen', 304, 600, 570, 664),
  icon('gem', 420, 868, 150, 140, { rot: -15 }), icon('gem', 596, 894, 112, 104, { rot: 17 }),
  [[170, 640, 110], [920, 700, 130], [100, 1000, 90], [990, 1080, 100], [560, 590, 80]].map(([x, y, s]) => icon('sparkle', x, y, s)),
  reward(135, 1500, 270, 'coins', '+450'), reward(455, 1500, 270, 'gem', '+10'), reward(775, 1500, 270, 'rocket', '+2'),
  button(264, 1830, 650, 190, 'blue', 'CLAIM X2', 76, { icon: 'playAd' }),
  button(314, 2075, 550, 140, 'green', 'CLAIM', 64),
);

module.exports = [mainMenu, shop, starterOffer, noAds, daily, tasks, wheel, warChest, skillChoice, roadMap, leaderboard, seasonPass, chestReward]
  .map((build) => build());
