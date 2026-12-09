(() => {
  // preview/three.module.min.js
  var t = "160";
  var l = 1;
  var c = 2;
  var h = 3;
  var u = 0;
  var d = 1;
  var p = 2;
  var M = 100;
  var P = 204;
  var L = 205;
  var Z = 0;
  var J = 1;
  var K = 2;
  var $ = 0;
  var Q = 1;
  var tt = 2;
  var et = 3;
  var nt = 4;
  var it = 5;
  var rt = 6;
  var ot = 300;
  var lt = 301;
  var ct = 302;
  var ht = 303;
  var ut = 304;
  var dt = 306;
  var pt = 1e3;
  var mt = 1001;
  var ft = 1002;
  var gt = 1003;
  var _t = 1004;
  var xt = 1005;
  var Mt = 1006;
  var St = 1007;
  var Et = 1008;
  var wt = 1009;
  var Ct = 1012;
  var Pt = 1013;
  var Lt = 1014;
  var It = 1015;
  var Ut = 1016;
  var Nt = 1017;
  var Dt = 1018;
  var Ot = 1020;
  var Bt = 1023;
  var Vt = 1026;
  var kt = 1027;
  var Wt = 1029;
  var jt = 1031;
  var qt = 1033;
  var Yt = 33776;
  var Zt = 33777;
  var Jt = 33778;
  var Kt = 33779;
  var $t = 35840;
  var Qt = 35841;
  var te = 35842;
  var ee = 35843;
  var ne = 36196;
  var ie = 37492;
  var re = 37496;
  var se = 37808;
  var ae = 37809;
  var oe = 37810;
  var le = 37811;
  var ce = 37812;
  var he = 37813;
  var ue = 37814;
  var de = 37815;
  var pe = 37816;
  var me = 37817;
  var fe = 37818;
  var ge = 37819;
  var _e = 37820;
  var ve = 37821;
  var xe = 36492;
  var ye = 36494;
  var Me = 36495;
  var be = 36284;
  var Ee = 36285;
  var Te = 36286;
  var Ce = 2300;
  var Pe = 2301;
  var Le = 2302;
  var Ie = 2400;
  var Ue = 2401;
  var Ne = 2402;
  var He = 3e3;
  var Ve = 3001;
  var je = "";
  var qe = "srgb";
  var Ye = "srgb-linear";
  var Ze = "display-p3";
  var Je = "display-p3-linear";
  var Ke = "linear";
  var $e = "srgb";
  var Qe = "rec709";
  var tn = "p3";
  var nn = 7680;
  var wn = 35044;
  var On = "300 es";
  var Fn = 1035;
  var Bn = 2e3;
  var zn = 2001;
  var Hn = class {
    addEventListener(t2, e) {
      void 0 === this._listeners && (this._listeners = {});
      const n = this._listeners;
      void 0 === n[t2] && (n[t2] = []), -1 === n[t2].indexOf(e) && n[t2].push(e);
    }
    hasEventListener(t2, e) {
      if (void 0 === this._listeners) return false;
      const n = this._listeners;
      return void 0 !== n[t2] && -1 !== n[t2].indexOf(e);
    }
    removeEventListener(t2, e) {
      if (void 0 === this._listeners) return;
      const n = this._listeners[t2];
      if (void 0 !== n) {
        const t3 = n.indexOf(e);
        -1 !== t3 && n.splice(t3, 1);
      }
    }
    dispatchEvent(t2) {
      if (void 0 === this._listeners) return;
      const e = this._listeners[t2.type];
      if (void 0 !== e) {
        t2.target = this;
        const n = e.slice(0);
        for (let e2 = 0, i = n.length; e2 < i; e2++) n[e2].call(this, t2);
        t2.target = null;
      }
    }
  };
  var Vn = ["00", "01", "02", "03", "04", "05", "06", "07", "08", "09", "0a", "0b", "0c", "0d", "0e", "0f", "10", "11", "12", "13", "14", "15", "16", "17", "18", "19", "1a", "1b", "1c", "1d", "1e", "1f", "20", "21", "22", "23", "24", "25", "26", "27", "28", "29", "2a", "2b", "2c", "2d", "2e", "2f", "30", "31", "32", "33", "34", "35", "36", "37", "38", "39", "3a", "3b", "3c", "3d", "3e", "3f", "40", "41", "42", "43", "44", "45", "46", "47", "48", "49", "4a", "4b", "4c", "4d", "4e", "4f", "50", "51", "52", "53", "54", "55", "56", "57", "58", "59", "5a", "5b", "5c", "5d", "5e", "5f", "60", "61", "62", "63", "64", "65", "66", "67", "68", "69", "6a", "6b", "6c", "6d", "6e", "6f", "70", "71", "72", "73", "74", "75", "76", "77", "78", "79", "7a", "7b", "7c", "7d", "7e", "7f", "80", "81", "82", "83", "84", "85", "86", "87", "88", "89", "8a", "8b", "8c", "8d", "8e", "8f", "90", "91", "92", "93", "94", "95", "96", "97", "98", "99", "9a", "9b", "9c", "9d", "9e", "9f", "a0", "a1", "a2", "a3", "a4", "a5", "a6", "a7", "a8", "a9", "aa", "ab", "ac", "ad", "ae", "af", "b0", "b1", "b2", "b3", "b4", "b5", "b6", "b7", "b8", "b9", "ba", "bb", "bc", "bd", "be", "bf", "c0", "c1", "c2", "c3", "c4", "c5", "c6", "c7", "c8", "c9", "ca", "cb", "cc", "cd", "ce", "cf", "d0", "d1", "d2", "d3", "d4", "d5", "d6", "d7", "d8", "d9", "da", "db", "dc", "dd", "de", "df", "e0", "e1", "e2", "e3", "e4", "e5", "e6", "e7", "e8", "e9", "ea", "eb", "ec", "ed", "ee", "ef", "f0", "f1", "f2", "f3", "f4", "f5", "f6", "f7", "f8", "f9", "fa", "fb", "fc", "fd", "fe", "ff"];
  var kn = 1234567;
  var Gn = Math.PI / 180;
  var Wn = 180 / Math.PI;
  function Xn() {
    const t2 = 4294967295 * Math.random() | 0, e = 4294967295 * Math.random() | 0, n = 4294967295 * Math.random() | 0, i = 4294967295 * Math.random() | 0;
    return (Vn[255 & t2] + Vn[t2 >> 8 & 255] + Vn[t2 >> 16 & 255] + Vn[t2 >> 24 & 255] + "-" + Vn[255 & e] + Vn[e >> 8 & 255] + "-" + Vn[e >> 16 & 15 | 64] + Vn[e >> 24 & 255] + "-" + Vn[63 & n | 128] + Vn[n >> 8 & 255] + "-" + Vn[n >> 16 & 255] + Vn[n >> 24 & 255] + Vn[255 & i] + Vn[i >> 8 & 255] + Vn[i >> 16 & 255] + Vn[i >> 24 & 255]).toLowerCase();
  }
  function jn(t2, e, n) {
    return Math.max(e, Math.min(n, t2));
  }
  function qn(t2, e) {
    return (t2 % e + e) % e;
  }
  function Yn(t2, e, n) {
    return (1 - n) * t2 + n * e;
  }
  function Zn(t2) {
    return 0 == (t2 & t2 - 1) && 0 !== t2;
  }
  function Jn(t2) {
    return Math.pow(2, Math.floor(Math.log(t2) / Math.LN2));
  }
  function Kn(t2, e) {
    switch (e.constructor) {
      case Float32Array:
        return t2;
      case Uint32Array:
        return t2 / 4294967295;
      case Uint16Array:
        return t2 / 65535;
      case Uint8Array:
        return t2 / 255;
      case Int32Array:
        return Math.max(t2 / 2147483647, -1);
      case Int16Array:
        return Math.max(t2 / 32767, -1);
      case Int8Array:
        return Math.max(t2 / 127, -1);
      default:
        throw new Error("Invalid component type.");
    }
  }
  function $n(t2, e) {
    switch (e.constructor) {
      case Float32Array:
        return t2;
      case Uint32Array:
        return Math.round(4294967295 * t2);
      case Uint16Array:
        return Math.round(65535 * t2);
      case Uint8Array:
        return Math.round(255 * t2);
      case Int32Array:
        return Math.round(2147483647 * t2);
      case Int16Array:
        return Math.round(32767 * t2);
      case Int8Array:
        return Math.round(127 * t2);
      default:
        throw new Error("Invalid component type.");
    }
  }
  var Qn = { DEG2RAD: Gn, RAD2DEG: Wn, generateUUID: Xn, clamp: jn, euclideanModulo: qn, mapLinear: function(t2, e, n, i, r) {
    return i + (t2 - e) * (r - i) / (n - e);
  }, inverseLerp: function(t2, e, n) {
    return t2 !== e ? (n - t2) / (e - t2) : 0;
  }, lerp: Yn, damp: function(t2, e, n, i) {
    return Yn(t2, e, 1 - Math.exp(-n * i));
  }, pingpong: function(t2, e = 1) {
    return e - Math.abs(qn(t2, 2 * e) - e);
  }, smoothstep: function(t2, e, n) {
    return t2 <= e ? 0 : t2 >= n ? 1 : (t2 = (t2 - e) / (n - e)) * t2 * (3 - 2 * t2);
  }, smootherstep: function(t2, e, n) {
    return t2 <= e ? 0 : t2 >= n ? 1 : (t2 = (t2 - e) / (n - e)) * t2 * t2 * (t2 * (6 * t2 - 15) + 10);
  }, randInt: function(t2, e) {
    return t2 + Math.floor(Math.random() * (e - t2 + 1));
  }, randFloat: function(t2, e) {
    return t2 + Math.random() * (e - t2);
  }, randFloatSpread: function(t2) {
    return t2 * (0.5 - Math.random());
  }, seededRandom: function(t2) {
    void 0 !== t2 && (kn = t2);
    let e = kn += 1831565813;
    return e = Math.imul(e ^ e >>> 15, 1 | e), e ^= e + Math.imul(e ^ e >>> 7, 61 | e), ((e ^ e >>> 14) >>> 0) / 4294967296;
  }, degToRad: function(t2) {
    return t2 * Gn;
  }, radToDeg: function(t2) {
    return t2 * Wn;
  }, isPowerOfTwo: Zn, ceilPowerOfTwo: function(t2) {
    return Math.pow(2, Math.ceil(Math.log(t2) / Math.LN2));
  }, floorPowerOfTwo: Jn, setQuaternionFromProperEuler: function(t2, e, n, i, r) {
    const s = Math.cos, a = Math.sin, o = s(n / 2), l2 = a(n / 2), c2 = s((e + i) / 2), h2 = a((e + i) / 2), u2 = s((e - i) / 2), d2 = a((e - i) / 2), p2 = s((i - e) / 2), m = a((i - e) / 2);
    switch (r) {
      case "XYX":
        t2.set(o * h2, l2 * u2, l2 * d2, o * c2);
        break;
      case "YZY":
        t2.set(l2 * d2, o * h2, l2 * u2, o * c2);
        break;
      case "ZXZ":
        t2.set(l2 * u2, l2 * d2, o * h2, o * c2);
        break;
      case "XZX":
        t2.set(o * h2, l2 * m, l2 * p2, o * c2);
        break;
      case "YXY":
        t2.set(l2 * p2, o * h2, l2 * m, o * c2);
        break;
      case "ZYZ":
        t2.set(l2 * m, l2 * p2, o * h2, o * c2);
        break;
      default:
        console.warn("THREE.MathUtils: .setQuaternionFromProperEuler() encountered an unknown order: " + r);
    }
  }, normalize: $n, denormalize: Kn };
  var ti = class _ti {
    constructor(t2 = 0, e = 0) {
      _ti.prototype.isVector2 = true, this.x = t2, this.y = e;
    }
    get width() {
      return this.x;
    }
    set width(t2) {
      this.x = t2;
    }
    get height() {
      return this.y;
    }
    set height(t2) {
      this.y = t2;
    }
    set(t2, e) {
      return this.x = t2, this.y = e, this;
    }
    setScalar(t2) {
      return this.x = t2, this.y = t2, this;
    }
    setX(t2) {
      return this.x = t2, this;
    }
    setY(t2) {
      return this.y = t2, this;
    }
    setComponent(t2, e) {
      switch (t2) {
        case 0:
          this.x = e;
          break;
        case 1:
          this.y = e;
          break;
        default:
          throw new Error("index is out of range: " + t2);
      }
      return this;
    }
    getComponent(t2) {
      switch (t2) {
        case 0:
          return this.x;
        case 1:
          return this.y;
        default:
          throw new Error("index is out of range: " + t2);
      }
    }
    clone() {
      return new this.constructor(this.x, this.y);
    }
    copy(t2) {
      return this.x = t2.x, this.y = t2.y, this;
    }
    add(t2) {
      return this.x += t2.x, this.y += t2.y, this;
    }
    addScalar(t2) {
      return this.x += t2, this.y += t2, this;
    }
    addVectors(t2, e) {
      return this.x = t2.x + e.x, this.y = t2.y + e.y, this;
    }
    addScaledVector(t2, e) {
      return this.x += t2.x * e, this.y += t2.y * e, this;
    }
    sub(t2) {
      return this.x -= t2.x, this.y -= t2.y, this;
    }
    subScalar(t2) {
      return this.x -= t2, this.y -= t2, this;
    }
    subVectors(t2, e) {
      return this.x = t2.x - e.x, this.y = t2.y - e.y, this;
    }
    multiply(t2) {
      return this.x *= t2.x, this.y *= t2.y, this;
    }
    multiplyScalar(t2) {
      return this.x *= t2, this.y *= t2, this;
    }
    divide(t2) {
      return this.x /= t2.x, this.y /= t2.y, this;
    }
    divideScalar(t2) {
      return this.multiplyScalar(1 / t2);
    }
    applyMatrix3(t2) {
      const e = this.x, n = this.y, i = t2.elements;
      return this.x = i[0] * e + i[3] * n + i[6], this.y = i[1] * e + i[4] * n + i[7], this;
    }
    min(t2) {
      return this.x = Math.min(this.x, t2.x), this.y = Math.min(this.y, t2.y), this;
    }
    max(t2) {
      return this.x = Math.max(this.x, t2.x), this.y = Math.max(this.y, t2.y), this;
    }
    clamp(t2, e) {
      return this.x = Math.max(t2.x, Math.min(e.x, this.x)), this.y = Math.max(t2.y, Math.min(e.y, this.y)), this;
    }
    clampScalar(t2, e) {
      return this.x = Math.max(t2, Math.min(e, this.x)), this.y = Math.max(t2, Math.min(e, this.y)), this;
    }
    clampLength(t2, e) {
      const n = this.length();
      return this.divideScalar(n || 1).multiplyScalar(Math.max(t2, Math.min(e, n)));
    }
    floor() {
      return this.x = Math.floor(this.x), this.y = Math.floor(this.y), this;
    }
    ceil() {
      return this.x = Math.ceil(this.x), this.y = Math.ceil(this.y), this;
    }
    round() {
      return this.x = Math.round(this.x), this.y = Math.round(this.y), this;
    }
    roundToZero() {
      return this.x = Math.trunc(this.x), this.y = Math.trunc(this.y), this;
    }
    negate() {
      return this.x = -this.x, this.y = -this.y, this;
    }
    dot(t2) {
      return this.x * t2.x + this.y * t2.y;
    }
    cross(t2) {
      return this.x * t2.y - this.y * t2.x;
    }
    lengthSq() {
      return this.x * this.x + this.y * this.y;
    }
    length() {
      return Math.sqrt(this.x * this.x + this.y * this.y);
    }
    manhattanLength() {
      return Math.abs(this.x) + Math.abs(this.y);
    }
    normalize() {
      return this.divideScalar(this.length() || 1);
    }
    angle() {
      return Math.atan2(-this.y, -this.x) + Math.PI;
    }
    angleTo(t2) {
      const e = Math.sqrt(this.lengthSq() * t2.lengthSq());
      if (0 === e) return Math.PI / 2;
      const n = this.dot(t2) / e;
      return Math.acos(jn(n, -1, 1));
    }
    distanceTo(t2) {
      return Math.sqrt(this.distanceToSquared(t2));
    }
    distanceToSquared(t2) {
      const e = this.x - t2.x, n = this.y - t2.y;
      return e * e + n * n;
    }
    manhattanDistanceTo(t2) {
      return Math.abs(this.x - t2.x) + Math.abs(this.y - t2.y);
    }
    setLength(t2) {
      return this.normalize().multiplyScalar(t2);
    }
    lerp(t2, e) {
      return this.x += (t2.x - this.x) * e, this.y += (t2.y - this.y) * e, this;
    }
    lerpVectors(t2, e, n) {
      return this.x = t2.x + (e.x - t2.x) * n, this.y = t2.y + (e.y - t2.y) * n, this;
    }
    equals(t2) {
      return t2.x === this.x && t2.y === this.y;
    }
    fromArray(t2, e = 0) {
      return this.x = t2[e], this.y = t2[e + 1], this;
    }
    toArray(t2 = [], e = 0) {
      return t2[e] = this.x, t2[e + 1] = this.y, t2;
    }
    fromBufferAttribute(t2, e) {
      return this.x = t2.getX(e), this.y = t2.getY(e), this;
    }
    rotateAround(t2, e) {
      const n = Math.cos(e), i = Math.sin(e), r = this.x - t2.x, s = this.y - t2.y;
      return this.x = r * n - s * i + t2.x, this.y = r * i + s * n + t2.y, this;
    }
    random() {
      return this.x = Math.random(), this.y = Math.random(), this;
    }
    *[Symbol.iterator]() {
      yield this.x, yield this.y;
    }
  };
  var ei = class _ei {
    constructor(t2, e, n, i, r, s, a, o, l2) {
      _ei.prototype.isMatrix3 = true, this.elements = [1, 0, 0, 0, 1, 0, 0, 0, 1], void 0 !== t2 && this.set(t2, e, n, i, r, s, a, o, l2);
    }
    set(t2, e, n, i, r, s, a, o, l2) {
      const c2 = this.elements;
      return c2[0] = t2, c2[1] = i, c2[2] = a, c2[3] = e, c2[4] = r, c2[5] = o, c2[6] = n, c2[7] = s, c2[8] = l2, this;
    }
    identity() {
      return this.set(1, 0, 0, 0, 1, 0, 0, 0, 1), this;
    }
    copy(t2) {
      const e = this.elements, n = t2.elements;
      return e[0] = n[0], e[1] = n[1], e[2] = n[2], e[3] = n[3], e[4] = n[4], e[5] = n[5], e[6] = n[6], e[7] = n[7], e[8] = n[8], this;
    }
    extractBasis(t2, e, n) {
      return t2.setFromMatrix3Column(this, 0), e.setFromMatrix3Column(this, 1), n.setFromMatrix3Column(this, 2), this;
    }
    setFromMatrix4(t2) {
      const e = t2.elements;
      return this.set(e[0], e[4], e[8], e[1], e[5], e[9], e[2], e[6], e[10]), this;
    }
    multiply(t2) {
      return this.multiplyMatrices(this, t2);
    }
    premultiply(t2) {
      return this.multiplyMatrices(t2, this);
    }
    multiplyMatrices(t2, e) {
      const n = t2.elements, i = e.elements, r = this.elements, s = n[0], a = n[3], o = n[6], l2 = n[1], c2 = n[4], h2 = n[7], u2 = n[2], d2 = n[5], p2 = n[8], m = i[0], f = i[3], g = i[6], _ = i[1], v = i[4], x = i[7], y = i[2], M2 = i[5], S = i[8];
      return r[0] = s * m + a * _ + o * y, r[3] = s * f + a * v + o * M2, r[6] = s * g + a * x + o * S, r[1] = l2 * m + c2 * _ + h2 * y, r[4] = l2 * f + c2 * v + h2 * M2, r[7] = l2 * g + c2 * x + h2 * S, r[2] = u2 * m + d2 * _ + p2 * y, r[5] = u2 * f + d2 * v + p2 * M2, r[8] = u2 * g + d2 * x + p2 * S, this;
    }
    multiplyScalar(t2) {
      const e = this.elements;
      return e[0] *= t2, e[3] *= t2, e[6] *= t2, e[1] *= t2, e[4] *= t2, e[7] *= t2, e[2] *= t2, e[5] *= t2, e[8] *= t2, this;
    }
    determinant() {
      const t2 = this.elements, e = t2[0], n = t2[1], i = t2[2], r = t2[3], s = t2[4], a = t2[5], o = t2[6], l2 = t2[7], c2 = t2[8];
      return e * s * c2 - e * a * l2 - n * r * c2 + n * a * o + i * r * l2 - i * s * o;
    }
    invert() {
      const t2 = this.elements, e = t2[0], n = t2[1], i = t2[2], r = t2[3], s = t2[4], a = t2[5], o = t2[6], l2 = t2[7], c2 = t2[8], h2 = c2 * s - a * l2, u2 = a * o - c2 * r, d2 = l2 * r - s * o, p2 = e * h2 + n * u2 + i * d2;
      if (0 === p2) return this.set(0, 0, 0, 0, 0, 0, 0, 0, 0);
      const m = 1 / p2;
      return t2[0] = h2 * m, t2[1] = (i * l2 - c2 * n) * m, t2[2] = (a * n - i * s) * m, t2[3] = u2 * m, t2[4] = (c2 * e - i * o) * m, t2[5] = (i * r - a * e) * m, t2[6] = d2 * m, t2[7] = (n * o - l2 * e) * m, t2[8] = (s * e - n * r) * m, this;
    }
    transpose() {
      let t2;
      const e = this.elements;
      return t2 = e[1], e[1] = e[3], e[3] = t2, t2 = e[2], e[2] = e[6], e[6] = t2, t2 = e[5], e[5] = e[7], e[7] = t2, this;
    }
    getNormalMatrix(t2) {
      return this.setFromMatrix4(t2).invert().transpose();
    }
    transposeIntoArray(t2) {
      const e = this.elements;
      return t2[0] = e[0], t2[1] = e[3], t2[2] = e[6], t2[3] = e[1], t2[4] = e[4], t2[5] = e[7], t2[6] = e[2], t2[7] = e[5], t2[8] = e[8], this;
    }
    setUvTransform(t2, e, n, i, r, s, a) {
      const o = Math.cos(r), l2 = Math.sin(r);
      return this.set(n * o, n * l2, -n * (o * s + l2 * a) + s + t2, -i * l2, i * o, -i * (-l2 * s + o * a) + a + e, 0, 0, 1), this;
    }
    scale(t2, e) {
      return this.premultiply(ni.makeScale(t2, e)), this;
    }
    rotate(t2) {
      return this.premultiply(ni.makeRotation(-t2)), this;
    }
    translate(t2, e) {
      return this.premultiply(ni.makeTranslation(t2, e)), this;
    }
    makeTranslation(t2, e) {
      return t2.isVector2 ? this.set(1, 0, t2.x, 0, 1, t2.y, 0, 0, 1) : this.set(1, 0, t2, 0, 1, e, 0, 0, 1), this;
    }
    makeRotation(t2) {
      const e = Math.cos(t2), n = Math.sin(t2);
      return this.set(e, -n, 0, n, e, 0, 0, 0, 1), this;
    }
    makeScale(t2, e) {
      return this.set(t2, 0, 0, 0, e, 0, 0, 0, 1), this;
    }
    equals(t2) {
      const e = this.elements, n = t2.elements;
      for (let t3 = 0; t3 < 9; t3++) if (e[t3] !== n[t3]) return false;
      return true;
    }
    fromArray(t2, e = 0) {
      for (let n = 0; n < 9; n++) this.elements[n] = t2[n + e];
      return this;
    }
    toArray(t2 = [], e = 0) {
      const n = this.elements;
      return t2[e] = n[0], t2[e + 1] = n[1], t2[e + 2] = n[2], t2[e + 3] = n[3], t2[e + 4] = n[4], t2[e + 5] = n[5], t2[e + 6] = n[6], t2[e + 7] = n[7], t2[e + 8] = n[8], t2;
    }
    clone() {
      return new this.constructor().fromArray(this.elements);
    }
  };
  var ni = new ei();
  function ii(t2) {
    for (let e = t2.length - 1; e >= 0; --e) if (t2[e] >= 65535) return true;
    return false;
  }
  function ai(t2) {
    return document.createElementNS("http://www.w3.org/1999/xhtml", t2);
  }
  function oi() {
    const t2 = ai("canvas");
    return t2.style.display = "block", t2;
  }
  var li = {};
  function ci(t2) {
    t2 in li || (li[t2] = true, console.warn(t2));
  }
  var hi = new ei().set(0.8224621, 0.177538, 0, 0.0331941, 0.9668058, 0, 0.0170827, 0.0723974, 0.9105199);
  var ui = new ei().set(1.2249401, -0.2249404, 0, -0.0420569, 1.0420571, 0, -0.0196376, -0.0786361, 1.0982735);
  var di = { [Ye]: { transfer: Ke, primaries: Qe, toReference: (t2) => t2, fromReference: (t2) => t2 }, [qe]: { transfer: $e, primaries: Qe, toReference: (t2) => t2.convertSRGBToLinear(), fromReference: (t2) => t2.convertLinearToSRGB() }, [Je]: { transfer: Ke, primaries: tn, toReference: (t2) => t2.applyMatrix3(ui), fromReference: (t2) => t2.applyMatrix3(hi) }, [Ze]: { transfer: $e, primaries: tn, toReference: (t2) => t2.convertSRGBToLinear().applyMatrix3(ui), fromReference: (t2) => t2.applyMatrix3(hi).convertLinearToSRGB() } };
  var pi = /* @__PURE__ */ new Set([Ye, Je]);
  var mi = { enabled: true, _workingColorSpace: Ye, get workingColorSpace() {
    return this._workingColorSpace;
  }, set workingColorSpace(t2) {
    if (!pi.has(t2)) throw new Error(`Unsupported working color space, "${t2}".`);
    this._workingColorSpace = t2;
  }, convert: function(t2, e, n) {
    if (false === this.enabled || e === n || !e || !n) return t2;
    const i = di[e].toReference;
    return (0, di[n].fromReference)(i(t2));
  }, fromWorkingColorSpace: function(t2, e) {
    return this.convert(t2, this._workingColorSpace, e);
  }, toWorkingColorSpace: function(t2, e) {
    return this.convert(t2, e, this._workingColorSpace);
  }, getPrimaries: function(t2) {
    return di[t2].primaries;
  }, getTransfer: function(t2) {
    return t2 === je ? Ke : di[t2].transfer;
  } };
  function fi(t2) {
    return t2 < 0.04045 ? 0.0773993808 * t2 : Math.pow(0.9478672986 * t2 + 0.0521327014, 2.4);
  }
  function gi(t2) {
    return t2 < 31308e-7 ? 12.92 * t2 : 1.055 * Math.pow(t2, 0.41666) - 0.055;
  }
  var _i;
  var vi = class {
    static getDataURL(t2) {
      if (/^data:/i.test(t2.src)) return t2.src;
      if ("undefined" == typeof HTMLCanvasElement) return t2.src;
      let e;
      if (t2 instanceof HTMLCanvasElement) e = t2;
      else {
        void 0 === _i && (_i = ai("canvas")), _i.width = t2.width, _i.height = t2.height;
        const n = _i.getContext("2d");
        t2 instanceof ImageData ? n.putImageData(t2, 0, 0) : n.drawImage(t2, 0, 0, t2.width, t2.height), e = _i;
      }
      return e.width > 2048 || e.height > 2048 ? (console.warn("THREE.ImageUtils.getDataURL: Image converted to jpg for performance reasons", t2), e.toDataURL("image/jpeg", 0.6)) : e.toDataURL("image/png");
    }
    static sRGBToLinear(t2) {
      if ("undefined" != typeof HTMLImageElement && t2 instanceof HTMLImageElement || "undefined" != typeof HTMLCanvasElement && t2 instanceof HTMLCanvasElement || "undefined" != typeof ImageBitmap && t2 instanceof ImageBitmap) {
        const e = ai("canvas");
        e.width = t2.width, e.height = t2.height;
        const n = e.getContext("2d");
        n.drawImage(t2, 0, 0, t2.width, t2.height);
        const i = n.getImageData(0, 0, t2.width, t2.height), r = i.data;
        for (let t3 = 0; t3 < r.length; t3++) r[t3] = 255 * fi(r[t3] / 255);
        return n.putImageData(i, 0, 0), e;
      }
      if (t2.data) {
        const e = t2.data.slice(0);
        for (let t3 = 0; t3 < e.length; t3++) e instanceof Uint8Array || e instanceof Uint8ClampedArray ? e[t3] = Math.floor(255 * fi(e[t3] / 255)) : e[t3] = fi(e[t3]);
        return { data: e, width: t2.width, height: t2.height };
      }
      return console.warn("THREE.ImageUtils.sRGBToLinear(): Unsupported image type. No color space conversion applied."), t2;
    }
  };
  var xi = 0;
  var yi = class {
    constructor(t2 = null) {
      this.isSource = true, Object.defineProperty(this, "id", { value: xi++ }), this.uuid = Xn(), this.data = t2, this.version = 0;
    }
    set needsUpdate(t2) {
      true === t2 && this.version++;
    }
    toJSON(t2) {
      const e = void 0 === t2 || "string" == typeof t2;
      if (!e && void 0 !== t2.images[this.uuid]) return t2.images[this.uuid];
      const n = { uuid: this.uuid, url: "" }, i = this.data;
      if (null !== i) {
        let t3;
        if (Array.isArray(i)) {
          t3 = [];
          for (let e2 = 0, n2 = i.length; e2 < n2; e2++) i[e2].isDataTexture ? t3.push(Mi(i[e2].image)) : t3.push(Mi(i[e2]));
        } else t3 = Mi(i);
        n.url = t3;
      }
      return e || (t2.images[this.uuid] = n), n;
    }
  };
  function Mi(t2) {
    return "undefined" != typeof HTMLImageElement && t2 instanceof HTMLImageElement || "undefined" != typeof HTMLCanvasElement && t2 instanceof HTMLCanvasElement || "undefined" != typeof ImageBitmap && t2 instanceof ImageBitmap ? vi.getDataURL(t2) : t2.data ? { data: Array.from(t2.data), width: t2.width, height: t2.height, type: t2.data.constructor.name } : (console.warn("THREE.Texture: Unable to serialize Texture."), {});
  }
  var Si = 0;
  var bi = class _bi extends Hn {
    constructor(t2 = _bi.DEFAULT_IMAGE, e = _bi.DEFAULT_MAPPING, n = 1001, i = 1001, r = 1006, s = 1008, a = 1023, o = 1009, l2 = _bi.DEFAULT_ANISOTROPY, c2 = "") {
      super(), this.isTexture = true, Object.defineProperty(this, "id", { value: Si++ }), this.uuid = Xn(), this.name = "", this.source = new yi(t2), this.mipmaps = [], this.mapping = e, this.channel = 0, this.wrapS = n, this.wrapT = i, this.magFilter = r, this.minFilter = s, this.anisotropy = l2, this.format = a, this.internalFormat = null, this.type = o, this.offset = new ti(0, 0), this.repeat = new ti(1, 1), this.center = new ti(0, 0), this.rotation = 0, this.matrixAutoUpdate = true, this.matrix = new ei(), this.generateMipmaps = true, this.premultiplyAlpha = false, this.flipY = true, this.unpackAlignment = 4, "string" == typeof c2 ? this.colorSpace = c2 : (ci("THREE.Texture: Property .encoding has been replaced by .colorSpace."), this.colorSpace = c2 === Ve ? qe : je), this.userData = {}, this.version = 0, this.onUpdate = null, this.isRenderTargetTexture = false, this.needsPMREMUpdate = false;
    }
    get image() {
      return this.source.data;
    }
    set image(t2 = null) {
      this.source.data = t2;
    }
    updateMatrix() {
      this.matrix.setUvTransform(this.offset.x, this.offset.y, this.repeat.x, this.repeat.y, this.rotation, this.center.x, this.center.y);
    }
    clone() {
      return new this.constructor().copy(this);
    }
    copy(t2) {
      return this.name = t2.name, this.source = t2.source, this.mipmaps = t2.mipmaps.slice(0), this.mapping = t2.mapping, this.channel = t2.channel, this.wrapS = t2.wrapS, this.wrapT = t2.wrapT, this.magFilter = t2.magFilter, this.minFilter = t2.minFilter, this.anisotropy = t2.anisotropy, this.format = t2.format, this.internalFormat = t2.internalFormat, this.type = t2.type, this.offset.copy(t2.offset), this.repeat.copy(t2.repeat), this.center.copy(t2.center), this.rotation = t2.rotation, this.matrixAutoUpdate = t2.matrixAutoUpdate, this.matrix.copy(t2.matrix), this.generateMipmaps = t2.generateMipmaps, this.premultiplyAlpha = t2.premultiplyAlpha, this.flipY = t2.flipY, this.unpackAlignment = t2.unpackAlignment, this.colorSpace = t2.colorSpace, this.userData = JSON.parse(JSON.stringify(t2.userData)), this.needsUpdate = true, this;
    }
    toJSON(t2) {
      const e = void 0 === t2 || "string" == typeof t2;
      if (!e && void 0 !== t2.textures[this.uuid]) return t2.textures[this.uuid];
      const n = { metadata: { version: 4.6, type: "Texture", generator: "Texture.toJSON" }, uuid: this.uuid, name: this.name, image: this.source.toJSON(t2).uuid, mapping: this.mapping, channel: this.channel, repeat: [this.repeat.x, this.repeat.y], offset: [this.offset.x, this.offset.y], center: [this.center.x, this.center.y], rotation: this.rotation, wrap: [this.wrapS, this.wrapT], format: this.format, internalFormat: this.internalFormat, type: this.type, colorSpace: this.colorSpace, minFilter: this.minFilter, magFilter: this.magFilter, anisotropy: this.anisotropy, flipY: this.flipY, generateMipmaps: this.generateMipmaps, premultiplyAlpha: this.premultiplyAlpha, unpackAlignment: this.unpackAlignment };
      return Object.keys(this.userData).length > 0 && (n.userData = this.userData), e || (t2.textures[this.uuid] = n), n;
    }
    dispose() {
      this.dispatchEvent({ type: "dispose" });
    }
    transformUv(t2) {
      if (this.mapping !== ot) return t2;
      if (t2.applyMatrix3(this.matrix), t2.x < 0 || t2.x > 1) switch (this.wrapS) {
        case pt:
          t2.x = t2.x - Math.floor(t2.x);
          break;
        case mt:
          t2.x = t2.x < 0 ? 0 : 1;
          break;
        case ft:
          1 === Math.abs(Math.floor(t2.x) % 2) ? t2.x = Math.ceil(t2.x) - t2.x : t2.x = t2.x - Math.floor(t2.x);
      }
      if (t2.y < 0 || t2.y > 1) switch (this.wrapT) {
        case pt:
          t2.y = t2.y - Math.floor(t2.y);
          break;
        case mt:
          t2.y = t2.y < 0 ? 0 : 1;
          break;
        case ft:
          1 === Math.abs(Math.floor(t2.y) % 2) ? t2.y = Math.ceil(t2.y) - t2.y : t2.y = t2.y - Math.floor(t2.y);
      }
      return this.flipY && (t2.y = 1 - t2.y), t2;
    }
    set needsUpdate(t2) {
      true === t2 && (this.version++, this.source.needsUpdate = true);
    }
    get encoding() {
      return ci("THREE.Texture: Property .encoding has been replaced by .colorSpace."), this.colorSpace === qe ? Ve : He;
    }
    set encoding(t2) {
      ci("THREE.Texture: Property .encoding has been replaced by .colorSpace."), this.colorSpace = t2 === Ve ? qe : je;
    }
  };
  bi.DEFAULT_IMAGE = null, bi.DEFAULT_MAPPING = ot, bi.DEFAULT_ANISOTROPY = 1;
  var Ei = class _Ei {
    constructor(t2 = 0, e = 0, n = 0, i = 1) {
      _Ei.prototype.isVector4 = true, this.x = t2, this.y = e, this.z = n, this.w = i;
    }
    get width() {
      return this.z;
    }
    set width(t2) {
      this.z = t2;
    }
    get height() {
      return this.w;
    }
    set height(t2) {
      this.w = t2;
    }
    set(t2, e, n, i) {
      return this.x = t2, this.y = e, this.z = n, this.w = i, this;
    }
    setScalar(t2) {
      return this.x = t2, this.y = t2, this.z = t2, this.w = t2, this;
    }
    setX(t2) {
      return this.x = t2, this;
    }
    setY(t2) {
      return this.y = t2, this;
    }
    setZ(t2) {
      return this.z = t2, this;
    }
    setW(t2) {
      return this.w = t2, this;
    }
    setComponent(t2, e) {
      switch (t2) {
        case 0:
          this.x = e;
          break;
        case 1:
          this.y = e;
          break;
        case 2:
          this.z = e;
          break;
        case 3:
          this.w = e;
          break;
        default:
          throw new Error("index is out of range: " + t2);
      }
      return this;
    }
    getComponent(t2) {
      switch (t2) {
        case 0:
          return this.x;
        case 1:
          return this.y;
        case 2:
          return this.z;
        case 3:
          return this.w;
        default:
          throw new Error("index is out of range: " + t2);
      }
    }
    clone() {
      return new this.constructor(this.x, this.y, this.z, this.w);
    }
    copy(t2) {
      return this.x = t2.x, this.y = t2.y, this.z = t2.z, this.w = void 0 !== t2.w ? t2.w : 1, this;
    }
    add(t2) {
      return this.x += t2.x, this.y += t2.y, this.z += t2.z, this.w += t2.w, this;
    }
    addScalar(t2) {
      return this.x += t2, this.y += t2, this.z += t2, this.w += t2, this;
    }
    addVectors(t2, e) {
      return this.x = t2.x + e.x, this.y = t2.y + e.y, this.z = t2.z + e.z, this.w = t2.w + e.w, this;
    }
    addScaledVector(t2, e) {
      return this.x += t2.x * e, this.y += t2.y * e, this.z += t2.z * e, this.w += t2.w * e, this;
    }
    sub(t2) {
      return this.x -= t2.x, this.y -= t2.y, this.z -= t2.z, this.w -= t2.w, this;
    }
    subScalar(t2) {
      return this.x -= t2, this.y -= t2, this.z -= t2, this.w -= t2, this;
    }
    subVectors(t2, e) {
      return this.x = t2.x - e.x, this.y = t2.y - e.y, this.z = t2.z - e.z, this.w = t2.w - e.w, this;
    }
    multiply(t2) {
      return this.x *= t2.x, this.y *= t2.y, this.z *= t2.z, this.w *= t2.w, this;
    }
    multiplyScalar(t2) {
      return this.x *= t2, this.y *= t2, this.z *= t2, this.w *= t2, this;
    }
    applyMatrix4(t2) {
      const e = this.x, n = this.y, i = this.z, r = this.w, s = t2.elements;
      return this.x = s[0] * e + s[4] * n + s[8] * i + s[12] * r, this.y = s[1] * e + s[5] * n + s[9] * i + s[13] * r, this.z = s[2] * e + s[6] * n + s[10] * i + s[14] * r, this.w = s[3] * e + s[7] * n + s[11] * i + s[15] * r, this;
    }
    divideScalar(t2) {
      return this.multiplyScalar(1 / t2);
    }
    setAxisAngleFromQuaternion(t2) {
      this.w = 2 * Math.acos(t2.w);
      const e = Math.sqrt(1 - t2.w * t2.w);
      return e < 1e-4 ? (this.x = 1, this.y = 0, this.z = 0) : (this.x = t2.x / e, this.y = t2.y / e, this.z = t2.z / e), this;
    }
    setAxisAngleFromRotationMatrix(t2) {
      let e, n, i, r;
      const s = 0.01, a = 0.1, o = t2.elements, l2 = o[0], c2 = o[4], h2 = o[8], u2 = o[1], d2 = o[5], p2 = o[9], m = o[2], f = o[6], g = o[10];
      if (Math.abs(c2 - u2) < s && Math.abs(h2 - m) < s && Math.abs(p2 - f) < s) {
        if (Math.abs(c2 + u2) < a && Math.abs(h2 + m) < a && Math.abs(p2 + f) < a && Math.abs(l2 + d2 + g - 3) < a) return this.set(1, 0, 0, 0), this;
        e = Math.PI;
        const t3 = (l2 + 1) / 2, o2 = (d2 + 1) / 2, _2 = (g + 1) / 2, v = (c2 + u2) / 4, x = (h2 + m) / 4, y = (p2 + f) / 4;
        return t3 > o2 && t3 > _2 ? t3 < s ? (n = 0, i = 0.707106781, r = 0.707106781) : (n = Math.sqrt(t3), i = v / n, r = x / n) : o2 > _2 ? o2 < s ? (n = 0.707106781, i = 0, r = 0.707106781) : (i = Math.sqrt(o2), n = v / i, r = y / i) : _2 < s ? (n = 0.707106781, i = 0.707106781, r = 0) : (r = Math.sqrt(_2), n = x / r, i = y / r), this.set(n, i, r, e), this;
      }
      let _ = Math.sqrt((f - p2) * (f - p2) + (h2 - m) * (h2 - m) + (u2 - c2) * (u2 - c2));
      return Math.abs(_) < 1e-3 && (_ = 1), this.x = (f - p2) / _, this.y = (h2 - m) / _, this.z = (u2 - c2) / _, this.w = Math.acos((l2 + d2 + g - 1) / 2), this;
    }
    min(t2) {
      return this.x = Math.min(this.x, t2.x), this.y = Math.min(this.y, t2.y), this.z = Math.min(this.z, t2.z), this.w = Math.min(this.w, t2.w), this;
    }
    max(t2) {
      return this.x = Math.max(this.x, t2.x), this.y = Math.max(this.y, t2.y), this.z = Math.max(this.z, t2.z), this.w = Math.max(this.w, t2.w), this;
    }
    clamp(t2, e) {
      return this.x = Math.max(t2.x, Math.min(e.x, this.x)), this.y = Math.max(t2.y, Math.min(e.y, this.y)), this.z = Math.max(t2.z, Math.min(e.z, this.z)), this.w = Math.max(t2.w, Math.min(e.w, this.w)), this;
    }
    clampScalar(t2, e) {
      return this.x = Math.max(t2, Math.min(e, this.x)), this.y = Math.max(t2, Math.min(e, this.y)), this.z = Math.max(t2, Math.min(e, this.z)), this.w = Math.max(t2, Math.min(e, this.w)), this;
    }
    clampLength(t2, e) {
      const n = this.length();
      return this.divideScalar(n || 1).multiplyScalar(Math.max(t2, Math.min(e, n)));
    }
    floor() {
      return this.x = Math.floor(this.x), this.y = Math.floor(this.y), this.z = Math.floor(this.z), this.w = Math.floor(this.w), this;
    }
    ceil() {
      return this.x = Math.ceil(this.x), this.y = Math.ceil(this.y), this.z = Math.ceil(this.z), this.w = Math.ceil(this.w), this;
    }
    round() {
      return this.x = Math.round(this.x), this.y = Math.round(this.y), this.z = Math.round(this.z), this.w = Math.round(this.w), this;
    }
    roundToZero() {
      return this.x = Math.trunc(this.x), this.y = Math.trunc(this.y), this.z = Math.trunc(this.z), this.w = Math.trunc(this.w), this;
    }
    negate() {
      return this.x = -this.x, this.y = -this.y, this.z = -this.z, this.w = -this.w, this;
    }
    dot(t2) {
      return this.x * t2.x + this.y * t2.y + this.z * t2.z + this.w * t2.w;
    }
    lengthSq() {
      return this.x * this.x + this.y * this.y + this.z * this.z + this.w * this.w;
    }
    length() {
      return Math.sqrt(this.x * this.x + this.y * this.y + this.z * this.z + this.w * this.w);
    }
    manhattanLength() {
      return Math.abs(this.x) + Math.abs(this.y) + Math.abs(this.z) + Math.abs(this.w);
    }
    normalize() {
      return this.divideScalar(this.length() || 1);
    }
    setLength(t2) {
      return this.normalize().multiplyScalar(t2);
    }
    lerp(t2, e) {
      return this.x += (t2.x - this.x) * e, this.y += (t2.y - this.y) * e, this.z += (t2.z - this.z) * e, this.w += (t2.w - this.w) * e, this;
    }
    lerpVectors(t2, e, n) {
      return this.x = t2.x + (e.x - t2.x) * n, this.y = t2.y + (e.y - t2.y) * n, this.z = t2.z + (e.z - t2.z) * n, this.w = t2.w + (e.w - t2.w) * n, this;
    }
    equals(t2) {
      return t2.x === this.x && t2.y === this.y && t2.z === this.z && t2.w === this.w;
    }
    fromArray(t2, e = 0) {
      return this.x = t2[e], this.y = t2[e + 1], this.z = t2[e + 2], this.w = t2[e + 3], this;
    }
    toArray(t2 = [], e = 0) {
      return t2[e] = this.x, t2[e + 1] = this.y, t2[e + 2] = this.z, t2[e + 3] = this.w, t2;
    }
    fromBufferAttribute(t2, e) {
      return this.x = t2.getX(e), this.y = t2.getY(e), this.z = t2.getZ(e), this.w = t2.getW(e), this;
    }
    random() {
      return this.x = Math.random(), this.y = Math.random(), this.z = Math.random(), this.w = Math.random(), this;
    }
    *[Symbol.iterator]() {
      yield this.x, yield this.y, yield this.z, yield this.w;
    }
  };
  var Ti = class extends Hn {
    constructor(t2 = 1, e = 1, n = {}) {
      super(), this.isRenderTarget = true, this.width = t2, this.height = e, this.depth = 1, this.scissor = new Ei(0, 0, t2, e), this.scissorTest = false, this.viewport = new Ei(0, 0, t2, e);
      const i = { width: t2, height: e, depth: 1 };
      void 0 !== n.encoding && (ci("THREE.WebGLRenderTarget: option.encoding has been replaced by option.colorSpace."), n.colorSpace = n.encoding === Ve ? qe : je), n = Object.assign({ generateMipmaps: false, internalFormat: null, minFilter: Mt, depthBuffer: true, stencilBuffer: false, depthTexture: null, samples: 0 }, n), this.texture = new bi(i, n.mapping, n.wrapS, n.wrapT, n.magFilter, n.minFilter, n.format, n.type, n.anisotropy, n.colorSpace), this.texture.isRenderTargetTexture = true, this.texture.flipY = false, this.texture.generateMipmaps = n.generateMipmaps, this.texture.internalFormat = n.internalFormat, this.depthBuffer = n.depthBuffer, this.stencilBuffer = n.stencilBuffer, this.depthTexture = n.depthTexture, this.samples = n.samples;
    }
    setSize(t2, e, n = 1) {
      this.width === t2 && this.height === e && this.depth === n || (this.width = t2, this.height = e, this.depth = n, this.texture.image.width = t2, this.texture.image.height = e, this.texture.image.depth = n, this.dispose()), this.viewport.set(0, 0, t2, e), this.scissor.set(0, 0, t2, e);
    }
    clone() {
      return new this.constructor().copy(this);
    }
    copy(t2) {
      this.width = t2.width, this.height = t2.height, this.depth = t2.depth, this.scissor.copy(t2.scissor), this.scissorTest = t2.scissorTest, this.viewport.copy(t2.viewport), this.texture = t2.texture.clone(), this.texture.isRenderTargetTexture = true;
      const e = Object.assign({}, t2.texture.image);
      return this.texture.source = new yi(e), this.depthBuffer = t2.depthBuffer, this.stencilBuffer = t2.stencilBuffer, null !== t2.depthTexture && (this.depthTexture = t2.depthTexture.clone()), this.samples = t2.samples, this;
    }
    dispose() {
      this.dispatchEvent({ type: "dispose" });
    }
  };
  var wi = class extends Ti {
    constructor(t2 = 1, e = 1, n = {}) {
      super(t2, e, n), this.isWebGLRenderTarget = true;
    }
  };
  var Ai = class extends bi {
    constructor(t2 = null, e = 1, n = 1, i = 1) {
      super(null), this.isDataArrayTexture = true, this.image = { data: t2, width: e, height: n, depth: i }, this.magFilter = gt, this.minFilter = gt, this.wrapR = mt, this.generateMipmaps = false, this.flipY = false, this.unpackAlignment = 1;
    }
  };
  var Ci = class extends bi {
    constructor(t2 = null, e = 1, n = 1, i = 1) {
      super(null), this.isData3DTexture = true, this.image = { data: t2, width: e, height: n, depth: i }, this.magFilter = gt, this.minFilter = gt, this.wrapR = mt, this.generateMipmaps = false, this.flipY = false, this.unpackAlignment = 1;
    }
  };
  var Ii = class {
    constructor(t2 = 0, e = 0, n = 0, i = 1) {
      this.isQuaternion = true, this._x = t2, this._y = e, this._z = n, this._w = i;
    }
    static slerpFlat(t2, e, n, i, r, s, a) {
      let o = n[i + 0], l2 = n[i + 1], c2 = n[i + 2], h2 = n[i + 3];
      const u2 = r[s + 0], d2 = r[s + 1], p2 = r[s + 2], m = r[s + 3];
      if (0 === a) return t2[e + 0] = o, t2[e + 1] = l2, t2[e + 2] = c2, void (t2[e + 3] = h2);
      if (1 === a) return t2[e + 0] = u2, t2[e + 1] = d2, t2[e + 2] = p2, void (t2[e + 3] = m);
      if (h2 !== m || o !== u2 || l2 !== d2 || c2 !== p2) {
        let t3 = 1 - a;
        const e2 = o * u2 + l2 * d2 + c2 * p2 + h2 * m, n2 = e2 >= 0 ? 1 : -1, i2 = 1 - e2 * e2;
        if (i2 > Number.EPSILON) {
          const r3 = Math.sqrt(i2), s2 = Math.atan2(r3, e2 * n2);
          t3 = Math.sin(t3 * s2) / r3, a = Math.sin(a * s2) / r3;
        }
        const r2 = a * n2;
        if (o = o * t3 + u2 * r2, l2 = l2 * t3 + d2 * r2, c2 = c2 * t3 + p2 * r2, h2 = h2 * t3 + m * r2, t3 === 1 - a) {
          const t4 = 1 / Math.sqrt(o * o + l2 * l2 + c2 * c2 + h2 * h2);
          o *= t4, l2 *= t4, c2 *= t4, h2 *= t4;
        }
      }
      t2[e] = o, t2[e + 1] = l2, t2[e + 2] = c2, t2[e + 3] = h2;
    }
    static multiplyQuaternionsFlat(t2, e, n, i, r, s) {
      const a = n[i], o = n[i + 1], l2 = n[i + 2], c2 = n[i + 3], h2 = r[s], u2 = r[s + 1], d2 = r[s + 2], p2 = r[s + 3];
      return t2[e] = a * p2 + c2 * h2 + o * d2 - l2 * u2, t2[e + 1] = o * p2 + c2 * u2 + l2 * h2 - a * d2, t2[e + 2] = l2 * p2 + c2 * d2 + a * u2 - o * h2, t2[e + 3] = c2 * p2 - a * h2 - o * u2 - l2 * d2, t2;
    }
    get x() {
      return this._x;
    }
    set x(t2) {
      this._x = t2, this._onChangeCallback();
    }
    get y() {
      return this._y;
    }
    set y(t2) {
      this._y = t2, this._onChangeCallback();
    }
    get z() {
      return this._z;
    }
    set z(t2) {
      this._z = t2, this._onChangeCallback();
    }
    get w() {
      return this._w;
    }
    set w(t2) {
      this._w = t2, this._onChangeCallback();
    }
    set(t2, e, n, i) {
      return this._x = t2, this._y = e, this._z = n, this._w = i, this._onChangeCallback(), this;
    }
    clone() {
      return new this.constructor(this._x, this._y, this._z, this._w);
    }
    copy(t2) {
      return this._x = t2.x, this._y = t2.y, this._z = t2.z, this._w = t2.w, this._onChangeCallback(), this;
    }
    setFromEuler(t2, e = true) {
      const n = t2._x, i = t2._y, r = t2._z, s = t2._order, a = Math.cos, o = Math.sin, l2 = a(n / 2), c2 = a(i / 2), h2 = a(r / 2), u2 = o(n / 2), d2 = o(i / 2), p2 = o(r / 2);
      switch (s) {
        case "XYZ":
          this._x = u2 * c2 * h2 + l2 * d2 * p2, this._y = l2 * d2 * h2 - u2 * c2 * p2, this._z = l2 * c2 * p2 + u2 * d2 * h2, this._w = l2 * c2 * h2 - u2 * d2 * p2;
          break;
        case "YXZ":
          this._x = u2 * c2 * h2 + l2 * d2 * p2, this._y = l2 * d2 * h2 - u2 * c2 * p2, this._z = l2 * c2 * p2 - u2 * d2 * h2, this._w = l2 * c2 * h2 + u2 * d2 * p2;
          break;
        case "ZXY":
          this._x = u2 * c2 * h2 - l2 * d2 * p2, this._y = l2 * d2 * h2 + u2 * c2 * p2, this._z = l2 * c2 * p2 + u2 * d2 * h2, this._w = l2 * c2 * h2 - u2 * d2 * p2;
          break;
        case "ZYX":
          this._x = u2 * c2 * h2 - l2 * d2 * p2, this._y = l2 * d2 * h2 + u2 * c2 * p2, this._z = l2 * c2 * p2 - u2 * d2 * h2, this._w = l2 * c2 * h2 + u2 * d2 * p2;
          break;
        case "YZX":
          this._x = u2 * c2 * h2 + l2 * d2 * p2, this._y = l2 * d2 * h2 + u2 * c2 * p2, this._z = l2 * c2 * p2 - u2 * d2 * h2, this._w = l2 * c2 * h2 - u2 * d2 * p2;
          break;
        case "XZY":
          this._x = u2 * c2 * h2 - l2 * d2 * p2, this._y = l2 * d2 * h2 - u2 * c2 * p2, this._z = l2 * c2 * p2 + u2 * d2 * h2, this._w = l2 * c2 * h2 + u2 * d2 * p2;
          break;
        default:
          console.warn("THREE.Quaternion: .setFromEuler() encountered an unknown order: " + s);
      }
      return true === e && this._onChangeCallback(), this;
    }
    setFromAxisAngle(t2, e) {
      const n = e / 2, i = Math.sin(n);
      return this._x = t2.x * i, this._y = t2.y * i, this._z = t2.z * i, this._w = Math.cos(n), this._onChangeCallback(), this;
    }
    setFromRotationMatrix(t2) {
      const e = t2.elements, n = e[0], i = e[4], r = e[8], s = e[1], a = e[5], o = e[9], l2 = e[2], c2 = e[6], h2 = e[10], u2 = n + a + h2;
      if (u2 > 0) {
        const t3 = 0.5 / Math.sqrt(u2 + 1);
        this._w = 0.25 / t3, this._x = (c2 - o) * t3, this._y = (r - l2) * t3, this._z = (s - i) * t3;
      } else if (n > a && n > h2) {
        const t3 = 2 * Math.sqrt(1 + n - a - h2);
        this._w = (c2 - o) / t3, this._x = 0.25 * t3, this._y = (i + s) / t3, this._z = (r + l2) / t3;
      } else if (a > h2) {
        const t3 = 2 * Math.sqrt(1 + a - n - h2);
        this._w = (r - l2) / t3, this._x = (i + s) / t3, this._y = 0.25 * t3, this._z = (o + c2) / t3;
      } else {
        const t3 = 2 * Math.sqrt(1 + h2 - n - a);
        this._w = (s - i) / t3, this._x = (r + l2) / t3, this._y = (o + c2) / t3, this._z = 0.25 * t3;
      }
      return this._onChangeCallback(), this;
    }
    setFromUnitVectors(t2, e) {
      let n = t2.dot(e) + 1;
      return n < Number.EPSILON ? (n = 0, Math.abs(t2.x) > Math.abs(t2.z) ? (this._x = -t2.y, this._y = t2.x, this._z = 0, this._w = n) : (this._x = 0, this._y = -t2.z, this._z = t2.y, this._w = n)) : (this._x = t2.y * e.z - t2.z * e.y, this._y = t2.z * e.x - t2.x * e.z, this._z = t2.x * e.y - t2.y * e.x, this._w = n), this.normalize();
    }
    angleTo(t2) {
      return 2 * Math.acos(Math.abs(jn(this.dot(t2), -1, 1)));
    }
    rotateTowards(t2, e) {
      const n = this.angleTo(t2);
      if (0 === n) return this;
      const i = Math.min(1, e / n);
      return this.slerp(t2, i), this;
    }
    identity() {
      return this.set(0, 0, 0, 1);
    }
    invert() {
      return this.conjugate();
    }
    conjugate() {
      return this._x *= -1, this._y *= -1, this._z *= -1, this._onChangeCallback(), this;
    }
    dot(t2) {
      return this._x * t2._x + this._y * t2._y + this._z * t2._z + this._w * t2._w;
    }
    lengthSq() {
      return this._x * this._x + this._y * this._y + this._z * this._z + this._w * this._w;
    }
    length() {
      return Math.sqrt(this._x * this._x + this._y * this._y + this._z * this._z + this._w * this._w);
    }
    normalize() {
      let t2 = this.length();
      return 0 === t2 ? (this._x = 0, this._y = 0, this._z = 0, this._w = 1) : (t2 = 1 / t2, this._x = this._x * t2, this._y = this._y * t2, this._z = this._z * t2, this._w = this._w * t2), this._onChangeCallback(), this;
    }
    multiply(t2) {
      return this.multiplyQuaternions(this, t2);
    }
    premultiply(t2) {
      return this.multiplyQuaternions(t2, this);
    }
    multiplyQuaternions(t2, e) {
      const n = t2._x, i = t2._y, r = t2._z, s = t2._w, a = e._x, o = e._y, l2 = e._z, c2 = e._w;
      return this._x = n * c2 + s * a + i * l2 - r * o, this._y = i * c2 + s * o + r * a - n * l2, this._z = r * c2 + s * l2 + n * o - i * a, this._w = s * c2 - n * a - i * o - r * l2, this._onChangeCallback(), this;
    }
    slerp(t2, e) {
      if (0 === e) return this;
      if (1 === e) return this.copy(t2);
      const n = this._x, i = this._y, r = this._z, s = this._w;
      let a = s * t2._w + n * t2._x + i * t2._y + r * t2._z;
      if (a < 0 ? (this._w = -t2._w, this._x = -t2._x, this._y = -t2._y, this._z = -t2._z, a = -a) : this.copy(t2), a >= 1) return this._w = s, this._x = n, this._y = i, this._z = r, this;
      const o = 1 - a * a;
      if (o <= Number.EPSILON) {
        const t3 = 1 - e;
        return this._w = t3 * s + e * this._w, this._x = t3 * n + e * this._x, this._y = t3 * i + e * this._y, this._z = t3 * r + e * this._z, this.normalize(), this;
      }
      const l2 = Math.sqrt(o), c2 = Math.atan2(l2, a), h2 = Math.sin((1 - e) * c2) / l2, u2 = Math.sin(e * c2) / l2;
      return this._w = s * h2 + this._w * u2, this._x = n * h2 + this._x * u2, this._y = i * h2 + this._y * u2, this._z = r * h2 + this._z * u2, this._onChangeCallback(), this;
    }
    slerpQuaternions(t2, e, n) {
      return this.copy(t2).slerp(e, n);
    }
    random() {
      const t2 = Math.random(), e = Math.sqrt(1 - t2), n = Math.sqrt(t2), i = 2 * Math.PI * Math.random(), r = 2 * Math.PI * Math.random();
      return this.set(e * Math.cos(i), n * Math.sin(r), n * Math.cos(r), e * Math.sin(i));
    }
    equals(t2) {
      return t2._x === this._x && t2._y === this._y && t2._z === this._z && t2._w === this._w;
    }
    fromArray(t2, e = 0) {
      return this._x = t2[e], this._y = t2[e + 1], this._z = t2[e + 2], this._w = t2[e + 3], this._onChangeCallback(), this;
    }
    toArray(t2 = [], e = 0) {
      return t2[e] = this._x, t2[e + 1] = this._y, t2[e + 2] = this._z, t2[e + 3] = this._w, t2;
    }
    fromBufferAttribute(t2, e) {
      return this._x = t2.getX(e), this._y = t2.getY(e), this._z = t2.getZ(e), this._w = t2.getW(e), this._onChangeCallback(), this;
    }
    toJSON() {
      return this.toArray();
    }
    _onChange(t2) {
      return this._onChangeCallback = t2, this;
    }
    _onChangeCallback() {
    }
    *[Symbol.iterator]() {
      yield this._x, yield this._y, yield this._z, yield this._w;
    }
  };
  var Ui = class _Ui {
    constructor(t2 = 0, e = 0, n = 0) {
      _Ui.prototype.isVector3 = true, this.x = t2, this.y = e, this.z = n;
    }
    set(t2, e, n) {
      return void 0 === n && (n = this.z), this.x = t2, this.y = e, this.z = n, this;
    }
    setScalar(t2) {
      return this.x = t2, this.y = t2, this.z = t2, this;
    }
    setX(t2) {
      return this.x = t2, this;
    }
    setY(t2) {
      return this.y = t2, this;
    }
    setZ(t2) {
      return this.z = t2, this;
    }
    setComponent(t2, e) {
      switch (t2) {
        case 0:
          this.x = e;
          break;
        case 1:
          this.y = e;
          break;
        case 2:
          this.z = e;
          break;
        default:
          throw new Error("index is out of range: " + t2);
      }
      return this;
    }
    getComponent(t2) {
      switch (t2) {
        case 0:
          return this.x;
        case 1:
          return this.y;
        case 2:
          return this.z;
        default:
          throw new Error("index is out of range: " + t2);
      }
    }
    clone() {
      return new this.constructor(this.x, this.y, this.z);
    }
    copy(t2) {
      return this.x = t2.x, this.y = t2.y, this.z = t2.z, this;
    }
    add(t2) {
      return this.x += t2.x, this.y += t2.y, this.z += t2.z, this;
    }
    addScalar(t2) {
      return this.x += t2, this.y += t2, this.z += t2, this;
    }
    addVectors(t2, e) {
      return this.x = t2.x + e.x, this.y = t2.y + e.y, this.z = t2.z + e.z, this;
    }
    addScaledVector(t2, e) {
      return this.x += t2.x * e, this.y += t2.y * e, this.z += t2.z * e, this;
    }
    sub(t2) {
      return this.x -= t2.x, this.y -= t2.y, this.z -= t2.z, this;
    }
    subScalar(t2) {
      return this.x -= t2, this.y -= t2, this.z -= t2, this;
    }
    subVectors(t2, e) {
      return this.x = t2.x - e.x, this.y = t2.y - e.y, this.z = t2.z - e.z, this;
    }
    multiply(t2) {
      return this.x *= t2.x, this.y *= t2.y, this.z *= t2.z, this;
    }
    multiplyScalar(t2) {
      return this.x *= t2, this.y *= t2, this.z *= t2, this;
    }
    multiplyVectors(t2, e) {
      return this.x = t2.x * e.x, this.y = t2.y * e.y, this.z = t2.z * e.z, this;
    }
    applyEuler(t2) {
      return this.applyQuaternion(Di.setFromEuler(t2));
    }
    applyAxisAngle(t2, e) {
      return this.applyQuaternion(Di.setFromAxisAngle(t2, e));
    }
    applyMatrix3(t2) {
      const e = this.x, n = this.y, i = this.z, r = t2.elements;
      return this.x = r[0] * e + r[3] * n + r[6] * i, this.y = r[1] * e + r[4] * n + r[7] * i, this.z = r[2] * e + r[5] * n + r[8] * i, this;
    }
    applyNormalMatrix(t2) {
      return this.applyMatrix3(t2).normalize();
    }
    applyMatrix4(t2) {
      const e = this.x, n = this.y, i = this.z, r = t2.elements, s = 1 / (r[3] * e + r[7] * n + r[11] * i + r[15]);
      return this.x = (r[0] * e + r[4] * n + r[8] * i + r[12]) * s, this.y = (r[1] * e + r[5] * n + r[9] * i + r[13]) * s, this.z = (r[2] * e + r[6] * n + r[10] * i + r[14]) * s, this;
    }
    applyQuaternion(t2) {
      const e = this.x, n = this.y, i = this.z, r = t2.x, s = t2.y, a = t2.z, o = t2.w, l2 = 2 * (s * i - a * n), c2 = 2 * (a * e - r * i), h2 = 2 * (r * n - s * e);
      return this.x = e + o * l2 + s * h2 - a * c2, this.y = n + o * c2 + a * l2 - r * h2, this.z = i + o * h2 + r * c2 - s * l2, this;
    }
    project(t2) {
      return this.applyMatrix4(t2.matrixWorldInverse).applyMatrix4(t2.projectionMatrix);
    }
    unproject(t2) {
      return this.applyMatrix4(t2.projectionMatrixInverse).applyMatrix4(t2.matrixWorld);
    }
    transformDirection(t2) {
      const e = this.x, n = this.y, i = this.z, r = t2.elements;
      return this.x = r[0] * e + r[4] * n + r[8] * i, this.y = r[1] * e + r[5] * n + r[9] * i, this.z = r[2] * e + r[6] * n + r[10] * i, this.normalize();
    }
    divide(t2) {
      return this.x /= t2.x, this.y /= t2.y, this.z /= t2.z, this;
    }
    divideScalar(t2) {
      return this.multiplyScalar(1 / t2);
    }
    min(t2) {
      return this.x = Math.min(this.x, t2.x), this.y = Math.min(this.y, t2.y), this.z = Math.min(this.z, t2.z), this;
    }
    max(t2) {
      return this.x = Math.max(this.x, t2.x), this.y = Math.max(this.y, t2.y), this.z = Math.max(this.z, t2.z), this;
    }
    clamp(t2, e) {
      return this.x = Math.max(t2.x, Math.min(e.x, this.x)), this.y = Math.max(t2.y, Math.min(e.y, this.y)), this.z = Math.max(t2.z, Math.min(e.z, this.z)), this;
    }
    clampScalar(t2, e) {
      return this.x = Math.max(t2, Math.min(e, this.x)), this.y = Math.max(t2, Math.min(e, this.y)), this.z = Math.max(t2, Math.min(e, this.z)), this;
    }
    clampLength(t2, e) {
      const n = this.length();
      return this.divideScalar(n || 1).multiplyScalar(Math.max(t2, Math.min(e, n)));
    }
    floor() {
      return this.x = Math.floor(this.x), this.y = Math.floor(this.y), this.z = Math.floor(this.z), this;
    }
    ceil() {
      return this.x = Math.ceil(this.x), this.y = Math.ceil(this.y), this.z = Math.ceil(this.z), this;
    }
    round() {
      return this.x = Math.round(this.x), this.y = Math.round(this.y), this.z = Math.round(this.z), this;
    }
    roundToZero() {
      return this.x = Math.trunc(this.x), this.y = Math.trunc(this.y), this.z = Math.trunc(this.z), this;
    }
    negate() {
      return this.x = -this.x, this.y = -this.y, this.z = -this.z, this;
    }
    dot(t2) {
      return this.x * t2.x + this.y * t2.y + this.z * t2.z;
    }
    lengthSq() {
      return this.x * this.x + this.y * this.y + this.z * this.z;
    }
    length() {
      return Math.sqrt(this.x * this.x + this.y * this.y + this.z * this.z);
    }
    manhattanLength() {
      return Math.abs(this.x) + Math.abs(this.y) + Math.abs(this.z);
    }
    normalize() {
      return this.divideScalar(this.length() || 1);
    }
    setLength(t2) {
      return this.normalize().multiplyScalar(t2);
    }
    lerp(t2, e) {
      return this.x += (t2.x - this.x) * e, this.y += (t2.y - this.y) * e, this.z += (t2.z - this.z) * e, this;
    }
    lerpVectors(t2, e, n) {
      return this.x = t2.x + (e.x - t2.x) * n, this.y = t2.y + (e.y - t2.y) * n, this.z = t2.z + (e.z - t2.z) * n, this;
    }
    cross(t2) {
      return this.crossVectors(this, t2);
    }
    crossVectors(t2, e) {
      const n = t2.x, i = t2.y, r = t2.z, s = e.x, a = e.y, o = e.z;
      return this.x = i * o - r * a, this.y = r * s - n * o, this.z = n * a - i * s, this;
    }
    projectOnVector(t2) {
      const e = t2.lengthSq();
      if (0 === e) return this.set(0, 0, 0);
      const n = t2.dot(this) / e;
      return this.copy(t2).multiplyScalar(n);
    }
    projectOnPlane(t2) {
      return Ni.copy(this).projectOnVector(t2), this.sub(Ni);
    }
    reflect(t2) {
      return this.sub(Ni.copy(t2).multiplyScalar(2 * this.dot(t2)));
    }
    angleTo(t2) {
      const e = Math.sqrt(this.lengthSq() * t2.lengthSq());
      if (0 === e) return Math.PI / 2;
      const n = this.dot(t2) / e;
      return Math.acos(jn(n, -1, 1));
    }
    distanceTo(t2) {
      return Math.sqrt(this.distanceToSquared(t2));
    }
    distanceToSquared(t2) {
      const e = this.x - t2.x, n = this.y - t2.y, i = this.z - t2.z;
      return e * e + n * n + i * i;
    }
    manhattanDistanceTo(t2) {
      return Math.abs(this.x - t2.x) + Math.abs(this.y - t2.y) + Math.abs(this.z - t2.z);
    }
    setFromSpherical(t2) {
      return this.setFromSphericalCoords(t2.radius, t2.phi, t2.theta);
    }
    setFromSphericalCoords(t2, e, n) {
      const i = Math.sin(e) * t2;
      return this.x = i * Math.sin(n), this.y = Math.cos(e) * t2, this.z = i * Math.cos(n), this;
    }
    setFromCylindrical(t2) {
      return this.setFromCylindricalCoords(t2.radius, t2.theta, t2.y);
    }
    setFromCylindricalCoords(t2, e, n) {
      return this.x = t2 * Math.sin(e), this.y = n, this.z = t2 * Math.cos(e), this;
    }
    setFromMatrixPosition(t2) {
      const e = t2.elements;
      return this.x = e[12], this.y = e[13], this.z = e[14], this;
    }
    setFromMatrixScale(t2) {
      const e = this.setFromMatrixColumn(t2, 0).length(), n = this.setFromMatrixColumn(t2, 1).length(), i = this.setFromMatrixColumn(t2, 2).length();
      return this.x = e, this.y = n, this.z = i, this;
    }
    setFromMatrixColumn(t2, e) {
      return this.fromArray(t2.elements, 4 * e);
    }
    setFromMatrix3Column(t2, e) {
      return this.fromArray(t2.elements, 3 * e);
    }
    setFromEuler(t2) {
      return this.x = t2._x, this.y = t2._y, this.z = t2._z, this;
    }
    setFromColor(t2) {
      return this.x = t2.r, this.y = t2.g, this.z = t2.b, this;
    }
    equals(t2) {
      return t2.x === this.x && t2.y === this.y && t2.z === this.z;
    }
    fromArray(t2, e = 0) {
      return this.x = t2[e], this.y = t2[e + 1], this.z = t2[e + 2], this;
    }
    toArray(t2 = [], e = 0) {
      return t2[e] = this.x, t2[e + 1] = this.y, t2[e + 2] = this.z, t2;
    }
    fromBufferAttribute(t2, e) {
      return this.x = t2.getX(e), this.y = t2.getY(e), this.z = t2.getZ(e), this;
    }
    random() {
      return this.x = Math.random(), this.y = Math.random(), this.z = Math.random(), this;
    }
    randomDirection() {
      const t2 = 2 * (Math.random() - 0.5), e = Math.random() * Math.PI * 2, n = Math.sqrt(1 - t2 ** 2);
      return this.x = n * Math.cos(e), this.y = n * Math.sin(e), this.z = t2, this;
    }
    *[Symbol.iterator]() {
      yield this.x, yield this.y, yield this.z;
    }
  };
  var Ni = new Ui();
  var Di = new Ii();
  var Oi = class {
    constructor(t2 = new Ui(1 / 0, 1 / 0, 1 / 0), e = new Ui(-1 / 0, -1 / 0, -1 / 0)) {
      this.isBox3 = true, this.min = t2, this.max = e;
    }
    set(t2, e) {
      return this.min.copy(t2), this.max.copy(e), this;
    }
    setFromArray(t2) {
      this.makeEmpty();
      for (let e = 0, n = t2.length; e < n; e += 3) this.expandByPoint(Bi.fromArray(t2, e));
      return this;
    }
    setFromBufferAttribute(t2) {
      this.makeEmpty();
      for (let e = 0, n = t2.count; e < n; e++) this.expandByPoint(Bi.fromBufferAttribute(t2, e));
      return this;
    }
    setFromPoints(t2) {
      this.makeEmpty();
      for (let e = 0, n = t2.length; e < n; e++) this.expandByPoint(t2[e]);
      return this;
    }
    setFromCenterAndSize(t2, e) {
      const n = Bi.copy(e).multiplyScalar(0.5);
      return this.min.copy(t2).sub(n), this.max.copy(t2).add(n), this;
    }
    setFromObject(t2, e = false) {
      return this.makeEmpty(), this.expandByObject(t2, e);
    }
    clone() {
      return new this.constructor().copy(this);
    }
    copy(t2) {
      return this.min.copy(t2.min), this.max.copy(t2.max), this;
    }
    makeEmpty() {
      return this.min.x = this.min.y = this.min.z = 1 / 0, this.max.x = this.max.y = this.max.z = -1 / 0, this;
    }
    isEmpty() {
      return this.max.x < this.min.x || this.max.y < this.min.y || this.max.z < this.min.z;
    }
    getCenter(t2) {
      return this.isEmpty() ? t2.set(0, 0, 0) : t2.addVectors(this.min, this.max).multiplyScalar(0.5);
    }
    getSize(t2) {
      return this.isEmpty() ? t2.set(0, 0, 0) : t2.subVectors(this.max, this.min);
    }
    expandByPoint(t2) {
      return this.min.min(t2), this.max.max(t2), this;
    }
    expandByVector(t2) {
      return this.min.sub(t2), this.max.add(t2), this;
    }
    expandByScalar(t2) {
      return this.min.addScalar(-t2), this.max.addScalar(t2), this;
    }
    expandByObject(t2, e = false) {
      t2.updateWorldMatrix(false, false);
      const n = t2.geometry;
      if (void 0 !== n) {
        const i2 = n.getAttribute("position");
        if (true === e && void 0 !== i2 && true !== t2.isInstancedMesh) for (let e2 = 0, n2 = i2.count; e2 < n2; e2++) true === t2.isMesh ? t2.getVertexPosition(e2, Bi) : Bi.fromBufferAttribute(i2, e2), Bi.applyMatrix4(t2.matrixWorld), this.expandByPoint(Bi);
        else void 0 !== t2.boundingBox ? (null === t2.boundingBox && t2.computeBoundingBox(), zi.copy(t2.boundingBox)) : (null === n.boundingBox && n.computeBoundingBox(), zi.copy(n.boundingBox)), zi.applyMatrix4(t2.matrixWorld), this.union(zi);
      }
      const i = t2.children;
      for (let t3 = 0, n2 = i.length; t3 < n2; t3++) this.expandByObject(i[t3], e);
      return this;
    }
    containsPoint(t2) {
      return !(t2.x < this.min.x || t2.x > this.max.x || t2.y < this.min.y || t2.y > this.max.y || t2.z < this.min.z || t2.z > this.max.z);
    }
    containsBox(t2) {
      return this.min.x <= t2.min.x && t2.max.x <= this.max.x && this.min.y <= t2.min.y && t2.max.y <= this.max.y && this.min.z <= t2.min.z && t2.max.z <= this.max.z;
    }
    getParameter(t2, e) {
      return e.set((t2.x - this.min.x) / (this.max.x - this.min.x), (t2.y - this.min.y) / (this.max.y - this.min.y), (t2.z - this.min.z) / (this.max.z - this.min.z));
    }
    intersectsBox(t2) {
      return !(t2.max.x < this.min.x || t2.min.x > this.max.x || t2.max.y < this.min.y || t2.min.y > this.max.y || t2.max.z < this.min.z || t2.min.z > this.max.z);
    }
    intersectsSphere(t2) {
      return this.clampPoint(t2.center, Bi), Bi.distanceToSquared(t2.center) <= t2.radius * t2.radius;
    }
    intersectsPlane(t2) {
      let e, n;
      return t2.normal.x > 0 ? (e = t2.normal.x * this.min.x, n = t2.normal.x * this.max.x) : (e = t2.normal.x * this.max.x, n = t2.normal.x * this.min.x), t2.normal.y > 0 ? (e += t2.normal.y * this.min.y, n += t2.normal.y * this.max.y) : (e += t2.normal.y * this.max.y, n += t2.normal.y * this.min.y), t2.normal.z > 0 ? (e += t2.normal.z * this.min.z, n += t2.normal.z * this.max.z) : (e += t2.normal.z * this.max.z, n += t2.normal.z * this.min.z), e <= -t2.constant && n >= -t2.constant;
    }
    intersectsTriangle(t2) {
      if (this.isEmpty()) return false;
      this.getCenter(ji), qi.subVectors(this.max, ji), Hi.subVectors(t2.a, ji), Vi.subVectors(t2.b, ji), ki.subVectors(t2.c, ji), Gi.subVectors(Vi, Hi), Wi.subVectors(ki, Vi), Xi.subVectors(Hi, ki);
      let e = [0, -Gi.z, Gi.y, 0, -Wi.z, Wi.y, 0, -Xi.z, Xi.y, Gi.z, 0, -Gi.x, Wi.z, 0, -Wi.x, Xi.z, 0, -Xi.x, -Gi.y, Gi.x, 0, -Wi.y, Wi.x, 0, -Xi.y, Xi.x, 0];
      return !!Ji(e, Hi, Vi, ki, qi) && (e = [1, 0, 0, 0, 1, 0, 0, 0, 1], !!Ji(e, Hi, Vi, ki, qi) && (Yi.crossVectors(Gi, Wi), e = [Yi.x, Yi.y, Yi.z], Ji(e, Hi, Vi, ki, qi)));
    }
    clampPoint(t2, e) {
      return e.copy(t2).clamp(this.min, this.max);
    }
    distanceToPoint(t2) {
      return this.clampPoint(t2, Bi).distanceTo(t2);
    }
    getBoundingSphere(t2) {
      return this.isEmpty() ? t2.makeEmpty() : (this.getCenter(t2.center), t2.radius = 0.5 * this.getSize(Bi).length()), t2;
    }
    intersect(t2) {
      return this.min.max(t2.min), this.max.min(t2.max), this.isEmpty() && this.makeEmpty(), this;
    }
    union(t2) {
      return this.min.min(t2.min), this.max.max(t2.max), this;
    }
    applyMatrix4(t2) {
      return this.isEmpty() || (Fi[0].set(this.min.x, this.min.y, this.min.z).applyMatrix4(t2), Fi[1].set(this.min.x, this.min.y, this.max.z).applyMatrix4(t2), Fi[2].set(this.min.x, this.max.y, this.min.z).applyMatrix4(t2), Fi[3].set(this.min.x, this.max.y, this.max.z).applyMatrix4(t2), Fi[4].set(this.max.x, this.min.y, this.min.z).applyMatrix4(t2), Fi[5].set(this.max.x, this.min.y, this.max.z).applyMatrix4(t2), Fi[6].set(this.max.x, this.max.y, this.min.z).applyMatrix4(t2), Fi[7].set(this.max.x, this.max.y, this.max.z).applyMatrix4(t2), this.setFromPoints(Fi)), this;
    }
    translate(t2) {
      return this.min.add(t2), this.max.add(t2), this;
    }
    equals(t2) {
      return t2.min.equals(this.min) && t2.max.equals(this.max);
    }
  };
  var Fi = [new Ui(), new Ui(), new Ui(), new Ui(), new Ui(), new Ui(), new Ui(), new Ui()];
  var Bi = new Ui();
  var zi = new Oi();
  var Hi = new Ui();
  var Vi = new Ui();
  var ki = new Ui();
  var Gi = new Ui();
  var Wi = new Ui();
  var Xi = new Ui();
  var ji = new Ui();
  var qi = new Ui();
  var Yi = new Ui();
  var Zi = new Ui();
  function Ji(t2, e, n, i, r) {
    for (let s = 0, a = t2.length - 3; s <= a; s += 3) {
      Zi.fromArray(t2, s);
      const a2 = r.x * Math.abs(Zi.x) + r.y * Math.abs(Zi.y) + r.z * Math.abs(Zi.z), o = e.dot(Zi), l2 = n.dot(Zi), c2 = i.dot(Zi);
      if (Math.max(-Math.max(o, l2, c2), Math.min(o, l2, c2)) > a2) return false;
    }
    return true;
  }
  var Ki = new Oi();
  var $i = new Ui();
  var Qi = new Ui();
  var tr = class {
    constructor(t2 = new Ui(), e = -1) {
      this.isSphere = true, this.center = t2, this.radius = e;
    }
    set(t2, e) {
      return this.center.copy(t2), this.radius = e, this;
    }
    setFromPoints(t2, e) {
      const n = this.center;
      void 0 !== e ? n.copy(e) : Ki.setFromPoints(t2).getCenter(n);
      let i = 0;
      for (let e2 = 0, r = t2.length; e2 < r; e2++) i = Math.max(i, n.distanceToSquared(t2[e2]));
      return this.radius = Math.sqrt(i), this;
    }
    copy(t2) {
      return this.center.copy(t2.center), this.radius = t2.radius, this;
    }
    isEmpty() {
      return this.radius < 0;
    }
    makeEmpty() {
      return this.center.set(0, 0, 0), this.radius = -1, this;
    }
    containsPoint(t2) {
      return t2.distanceToSquared(this.center) <= this.radius * this.radius;
    }
    distanceToPoint(t2) {
      return t2.distanceTo(this.center) - this.radius;
    }
    intersectsSphere(t2) {
      const e = this.radius + t2.radius;
      return t2.center.distanceToSquared(this.center) <= e * e;
    }
    intersectsBox(t2) {
      return t2.intersectsSphere(this);
    }
    intersectsPlane(t2) {
      return Math.abs(t2.distanceToPoint(this.center)) <= this.radius;
    }
    clampPoint(t2, e) {
      const n = this.center.distanceToSquared(t2);
      return e.copy(t2), n > this.radius * this.radius && (e.sub(this.center).normalize(), e.multiplyScalar(this.radius).add(this.center)), e;
    }
    getBoundingBox(t2) {
      return this.isEmpty() ? (t2.makeEmpty(), t2) : (t2.set(this.center, this.center), t2.expandByScalar(this.radius), t2);
    }
    applyMatrix4(t2) {
      return this.center.applyMatrix4(t2), this.radius = this.radius * t2.getMaxScaleOnAxis(), this;
    }
    translate(t2) {
      return this.center.add(t2), this;
    }
    expandByPoint(t2) {
      if (this.isEmpty()) return this.center.copy(t2), this.radius = 0, this;
      $i.subVectors(t2, this.center);
      const e = $i.lengthSq();
      if (e > this.radius * this.radius) {
        const t3 = Math.sqrt(e), n = 0.5 * (t3 - this.radius);
        this.center.addScaledVector($i, n / t3), this.radius += n;
      }
      return this;
    }
    union(t2) {
      return t2.isEmpty() ? this : this.isEmpty() ? (this.copy(t2), this) : (true === this.center.equals(t2.center) ? this.radius = Math.max(this.radius, t2.radius) : (Qi.subVectors(t2.center, this.center).setLength(t2.radius), this.expandByPoint($i.copy(t2.center).add(Qi)), this.expandByPoint($i.copy(t2.center).sub(Qi))), this);
    }
    equals(t2) {
      return t2.center.equals(this.center) && t2.radius === this.radius;
    }
    clone() {
      return new this.constructor().copy(this);
    }
  };
  var er = new Ui();
  var nr = new Ui();
  var ir = new Ui();
  var rr = new Ui();
  var sr = new Ui();
  var ar = new Ui();
  var or = new Ui();
  var lr = class {
    constructor(t2 = new Ui(), e = new Ui(0, 0, -1)) {
      this.origin = t2, this.direction = e;
    }
    set(t2, e) {
      return this.origin.copy(t2), this.direction.copy(e), this;
    }
    copy(t2) {
      return this.origin.copy(t2.origin), this.direction.copy(t2.direction), this;
    }
    at(t2, e) {
      return e.copy(this.origin).addScaledVector(this.direction, t2);
    }
    lookAt(t2) {
      return this.direction.copy(t2).sub(this.origin).normalize(), this;
    }
    recast(t2) {
      return this.origin.copy(this.at(t2, er)), this;
    }
    closestPointToPoint(t2, e) {
      e.subVectors(t2, this.origin);
      const n = e.dot(this.direction);
      return n < 0 ? e.copy(this.origin) : e.copy(this.origin).addScaledVector(this.direction, n);
    }
    distanceToPoint(t2) {
      return Math.sqrt(this.distanceSqToPoint(t2));
    }
    distanceSqToPoint(t2) {
      const e = er.subVectors(t2, this.origin).dot(this.direction);
      return e < 0 ? this.origin.distanceToSquared(t2) : (er.copy(this.origin).addScaledVector(this.direction, e), er.distanceToSquared(t2));
    }
    distanceSqToSegment(t2, e, n, i) {
      nr.copy(t2).add(e).multiplyScalar(0.5), ir.copy(e).sub(t2).normalize(), rr.copy(this.origin).sub(nr);
      const r = 0.5 * t2.distanceTo(e), s = -this.direction.dot(ir), a = rr.dot(this.direction), o = -rr.dot(ir), l2 = rr.lengthSq(), c2 = Math.abs(1 - s * s);
      let h2, u2, d2, p2;
      if (c2 > 0) if (h2 = s * o - a, u2 = s * a - o, p2 = r * c2, h2 >= 0) if (u2 >= -p2) if (u2 <= p2) {
        const t3 = 1 / c2;
        h2 *= t3, u2 *= t3, d2 = h2 * (h2 + s * u2 + 2 * a) + u2 * (s * h2 + u2 + 2 * o) + l2;
      } else u2 = r, h2 = Math.max(0, -(s * u2 + a)), d2 = -h2 * h2 + u2 * (u2 + 2 * o) + l2;
      else u2 = -r, h2 = Math.max(0, -(s * u2 + a)), d2 = -h2 * h2 + u2 * (u2 + 2 * o) + l2;
      else u2 <= -p2 ? (h2 = Math.max(0, -(-s * r + a)), u2 = h2 > 0 ? -r : Math.min(Math.max(-r, -o), r), d2 = -h2 * h2 + u2 * (u2 + 2 * o) + l2) : u2 <= p2 ? (h2 = 0, u2 = Math.min(Math.max(-r, -o), r), d2 = u2 * (u2 + 2 * o) + l2) : (h2 = Math.max(0, -(s * r + a)), u2 = h2 > 0 ? r : Math.min(Math.max(-r, -o), r), d2 = -h2 * h2 + u2 * (u2 + 2 * o) + l2);
      else u2 = s > 0 ? -r : r, h2 = Math.max(0, -(s * u2 + a)), d2 = -h2 * h2 + u2 * (u2 + 2 * o) + l2;
      return n && n.copy(this.origin).addScaledVector(this.direction, h2), i && i.copy(nr).addScaledVector(ir, u2), d2;
    }
    intersectSphere(t2, e) {
      er.subVectors(t2.center, this.origin);
      const n = er.dot(this.direction), i = er.dot(er) - n * n, r = t2.radius * t2.radius;
      if (i > r) return null;
      const s = Math.sqrt(r - i), a = n - s, o = n + s;
      return o < 0 ? null : a < 0 ? this.at(o, e) : this.at(a, e);
    }
    intersectsSphere(t2) {
      return this.distanceSqToPoint(t2.center) <= t2.radius * t2.radius;
    }
    distanceToPlane(t2) {
      const e = t2.normal.dot(this.direction);
      if (0 === e) return 0 === t2.distanceToPoint(this.origin) ? 0 : null;
      const n = -(this.origin.dot(t2.normal) + t2.constant) / e;
      return n >= 0 ? n : null;
    }
    intersectPlane(t2, e) {
      const n = this.distanceToPlane(t2);
      return null === n ? null : this.at(n, e);
    }
    intersectsPlane(t2) {
      const e = t2.distanceToPoint(this.origin);
      if (0 === e) return true;
      return t2.normal.dot(this.direction) * e < 0;
    }
    intersectBox(t2, e) {
      let n, i, r, s, a, o;
      const l2 = 1 / this.direction.x, c2 = 1 / this.direction.y, h2 = 1 / this.direction.z, u2 = this.origin;
      return l2 >= 0 ? (n = (t2.min.x - u2.x) * l2, i = (t2.max.x - u2.x) * l2) : (n = (t2.max.x - u2.x) * l2, i = (t2.min.x - u2.x) * l2), c2 >= 0 ? (r = (t2.min.y - u2.y) * c2, s = (t2.max.y - u2.y) * c2) : (r = (t2.max.y - u2.y) * c2, s = (t2.min.y - u2.y) * c2), n > s || r > i ? null : ((r > n || isNaN(n)) && (n = r), (s < i || isNaN(i)) && (i = s), h2 >= 0 ? (a = (t2.min.z - u2.z) * h2, o = (t2.max.z - u2.z) * h2) : (a = (t2.max.z - u2.z) * h2, o = (t2.min.z - u2.z) * h2), n > o || a > i ? null : ((a > n || n != n) && (n = a), (o < i || i != i) && (i = o), i < 0 ? null : this.at(n >= 0 ? n : i, e)));
    }
    intersectsBox(t2) {
      return null !== this.intersectBox(t2, er);
    }
    intersectTriangle(t2, e, n, i, r) {
      sr.subVectors(e, t2), ar.subVectors(n, t2), or.crossVectors(sr, ar);
      let s, a = this.direction.dot(or);
      if (a > 0) {
        if (i) return null;
        s = 1;
      } else {
        if (!(a < 0)) return null;
        s = -1, a = -a;
      }
      rr.subVectors(this.origin, t2);
      const o = s * this.direction.dot(ar.crossVectors(rr, ar));
      if (o < 0) return null;
      const l2 = s * this.direction.dot(sr.cross(rr));
      if (l2 < 0) return null;
      if (o + l2 > a) return null;
      const c2 = -s * rr.dot(or);
      return c2 < 0 ? null : this.at(c2 / a, r);
    }
    applyMatrix4(t2) {
      return this.origin.applyMatrix4(t2), this.direction.transformDirection(t2), this;
    }
    equals(t2) {
      return t2.origin.equals(this.origin) && t2.direction.equals(this.direction);
    }
    clone() {
      return new this.constructor().copy(this);
    }
  };
  var cr = class _cr {
    constructor(t2, e, n, i, r, s, a, o, l2, c2, h2, u2, d2, p2, m, f) {
      _cr.prototype.isMatrix4 = true, this.elements = [1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1], void 0 !== t2 && this.set(t2, e, n, i, r, s, a, o, l2, c2, h2, u2, d2, p2, m, f);
    }
    set(t2, e, n, i, r, s, a, o, l2, c2, h2, u2, d2, p2, m, f) {
      const g = this.elements;
      return g[0] = t2, g[4] = e, g[8] = n, g[12] = i, g[1] = r, g[5] = s, g[9] = a, g[13] = o, g[2] = l2, g[6] = c2, g[10] = h2, g[14] = u2, g[3] = d2, g[7] = p2, g[11] = m, g[15] = f, this;
    }
    identity() {
      return this.set(1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1), this;
    }
    clone() {
      return new _cr().fromArray(this.elements);
    }
    copy(t2) {
      const e = this.elements, n = t2.elements;
      return e[0] = n[0], e[1] = n[1], e[2] = n[2], e[3] = n[3], e[4] = n[4], e[5] = n[5], e[6] = n[6], e[7] = n[7], e[8] = n[8], e[9] = n[9], e[10] = n[10], e[11] = n[11], e[12] = n[12], e[13] = n[13], e[14] = n[14], e[15] = n[15], this;
    }
    copyPosition(t2) {
      const e = this.elements, n = t2.elements;
      return e[12] = n[12], e[13] = n[13], e[14] = n[14], this;
    }
    setFromMatrix3(t2) {
      const e = t2.elements;
      return this.set(e[0], e[3], e[6], 0, e[1], e[4], e[7], 0, e[2], e[5], e[8], 0, 0, 0, 0, 1), this;
    }
    extractBasis(t2, e, n) {
      return t2.setFromMatrixColumn(this, 0), e.setFromMatrixColumn(this, 1), n.setFromMatrixColumn(this, 2), this;
    }
    makeBasis(t2, e, n) {
      return this.set(t2.x, e.x, n.x, 0, t2.y, e.y, n.y, 0, t2.z, e.z, n.z, 0, 0, 0, 0, 1), this;
    }
    extractRotation(t2) {
      const e = this.elements, n = t2.elements, i = 1 / hr.setFromMatrixColumn(t2, 0).length(), r = 1 / hr.setFromMatrixColumn(t2, 1).length(), s = 1 / hr.setFromMatrixColumn(t2, 2).length();
      return e[0] = n[0] * i, e[1] = n[1] * i, e[2] = n[2] * i, e[3] = 0, e[4] = n[4] * r, e[5] = n[5] * r, e[6] = n[6] * r, e[7] = 0, e[8] = n[8] * s, e[9] = n[9] * s, e[10] = n[10] * s, e[11] = 0, e[12] = 0, e[13] = 0, e[14] = 0, e[15] = 1, this;
    }
    makeRotationFromEuler(t2) {
      const e = this.elements, n = t2.x, i = t2.y, r = t2.z, s = Math.cos(n), a = Math.sin(n), o = Math.cos(i), l2 = Math.sin(i), c2 = Math.cos(r), h2 = Math.sin(r);
      if ("XYZ" === t2.order) {
        const t3 = s * c2, n2 = s * h2, i2 = a * c2, r2 = a * h2;
        e[0] = o * c2, e[4] = -o * h2, e[8] = l2, e[1] = n2 + i2 * l2, e[5] = t3 - r2 * l2, e[9] = -a * o, e[2] = r2 - t3 * l2, e[6] = i2 + n2 * l2, e[10] = s * o;
      } else if ("YXZ" === t2.order) {
        const t3 = o * c2, n2 = o * h2, i2 = l2 * c2, r2 = l2 * h2;
        e[0] = t3 + r2 * a, e[4] = i2 * a - n2, e[8] = s * l2, e[1] = s * h2, e[5] = s * c2, e[9] = -a, e[2] = n2 * a - i2, e[6] = r2 + t3 * a, e[10] = s * o;
      } else if ("ZXY" === t2.order) {
        const t3 = o * c2, n2 = o * h2, i2 = l2 * c2, r2 = l2 * h2;
        e[0] = t3 - r2 * a, e[4] = -s * h2, e[8] = i2 + n2 * a, e[1] = n2 + i2 * a, e[5] = s * c2, e[9] = r2 - t3 * a, e[2] = -s * l2, e[6] = a, e[10] = s * o;
      } else if ("ZYX" === t2.order) {
        const t3 = s * c2, n2 = s * h2, i2 = a * c2, r2 = a * h2;
        e[0] = o * c2, e[4] = i2 * l2 - n2, e[8] = t3 * l2 + r2, e[1] = o * h2, e[5] = r2 * l2 + t3, e[9] = n2 * l2 - i2, e[2] = -l2, e[6] = a * o, e[10] = s * o;
      } else if ("YZX" === t2.order) {
        const t3 = s * o, n2 = s * l2, i2 = a * o, r2 = a * l2;
        e[0] = o * c2, e[4] = r2 - t3 * h2, e[8] = i2 * h2 + n2, e[1] = h2, e[5] = s * c2, e[9] = -a * c2, e[2] = -l2 * c2, e[6] = n2 * h2 + i2, e[10] = t3 - r2 * h2;
      } else if ("XZY" === t2.order) {
        const t3 = s * o, n2 = s * l2, i2 = a * o, r2 = a * l2;
        e[0] = o * c2, e[4] = -h2, e[8] = l2 * c2, e[1] = t3 * h2 + r2, e[5] = s * c2, e[9] = n2 * h2 - i2, e[2] = i2 * h2 - n2, e[6] = a * c2, e[10] = r2 * h2 + t3;
      }
      return e[3] = 0, e[7] = 0, e[11] = 0, e[12] = 0, e[13] = 0, e[14] = 0, e[15] = 1, this;
    }
    makeRotationFromQuaternion(t2) {
      return this.compose(dr, t2, pr);
    }
    lookAt(t2, e, n) {
      const i = this.elements;
      return gr.subVectors(t2, e), 0 === gr.lengthSq() && (gr.z = 1), gr.normalize(), mr.crossVectors(n, gr), 0 === mr.lengthSq() && (1 === Math.abs(n.z) ? gr.x += 1e-4 : gr.z += 1e-4, gr.normalize(), mr.crossVectors(n, gr)), mr.normalize(), fr.crossVectors(gr, mr), i[0] = mr.x, i[4] = fr.x, i[8] = gr.x, i[1] = mr.y, i[5] = fr.y, i[9] = gr.y, i[2] = mr.z, i[6] = fr.z, i[10] = gr.z, this;
    }
    multiply(t2) {
      return this.multiplyMatrices(this, t2);
    }
    premultiply(t2) {
      return this.multiplyMatrices(t2, this);
    }
    multiplyMatrices(t2, e) {
      const n = t2.elements, i = e.elements, r = this.elements, s = n[0], a = n[4], o = n[8], l2 = n[12], c2 = n[1], h2 = n[5], u2 = n[9], d2 = n[13], p2 = n[2], m = n[6], f = n[10], g = n[14], _ = n[3], v = n[7], x = n[11], y = n[15], M2 = i[0], S = i[4], b = i[8], E = i[12], T = i[1], w = i[5], A = i[9], R = i[13], C = i[2], P2 = i[6], L2 = i[10], I = i[14], U = i[3], N = i[7], D = i[11], O = i[15];
      return r[0] = s * M2 + a * T + o * C + l2 * U, r[4] = s * S + a * w + o * P2 + l2 * N, r[8] = s * b + a * A + o * L2 + l2 * D, r[12] = s * E + a * R + o * I + l2 * O, r[1] = c2 * M2 + h2 * T + u2 * C + d2 * U, r[5] = c2 * S + h2 * w + u2 * P2 + d2 * N, r[9] = c2 * b + h2 * A + u2 * L2 + d2 * D, r[13] = c2 * E + h2 * R + u2 * I + d2 * O, r[2] = p2 * M2 + m * T + f * C + g * U, r[6] = p2 * S + m * w + f * P2 + g * N, r[10] = p2 * b + m * A + f * L2 + g * D, r[14] = p2 * E + m * R + f * I + g * O, r[3] = _ * M2 + v * T + x * C + y * U, r[7] = _ * S + v * w + x * P2 + y * N, r[11] = _ * b + v * A + x * L2 + y * D, r[15] = _ * E + v * R + x * I + y * O, this;
    }
    multiplyScalar(t2) {
      const e = this.elements;
      return e[0] *= t2, e[4] *= t2, e[8] *= t2, e[12] *= t2, e[1] *= t2, e[5] *= t2, e[9] *= t2, e[13] *= t2, e[2] *= t2, e[6] *= t2, e[10] *= t2, e[14] *= t2, e[3] *= t2, e[7] *= t2, e[11] *= t2, e[15] *= t2, this;
    }
    determinant() {
      const t2 = this.elements, e = t2[0], n = t2[4], i = t2[8], r = t2[12], s = t2[1], a = t2[5], o = t2[9], l2 = t2[13], c2 = t2[2], h2 = t2[6], u2 = t2[10], d2 = t2[14];
      return t2[3] * (+r * o * h2 - i * l2 * h2 - r * a * u2 + n * l2 * u2 + i * a * d2 - n * o * d2) + t2[7] * (+e * o * d2 - e * l2 * u2 + r * s * u2 - i * s * d2 + i * l2 * c2 - r * o * c2) + t2[11] * (+e * l2 * h2 - e * a * d2 - r * s * h2 + n * s * d2 + r * a * c2 - n * l2 * c2) + t2[15] * (-i * a * c2 - e * o * h2 + e * a * u2 + i * s * h2 - n * s * u2 + n * o * c2);
    }
    transpose() {
      const t2 = this.elements;
      let e;
      return e = t2[1], t2[1] = t2[4], t2[4] = e, e = t2[2], t2[2] = t2[8], t2[8] = e, e = t2[6], t2[6] = t2[9], t2[9] = e, e = t2[3], t2[3] = t2[12], t2[12] = e, e = t2[7], t2[7] = t2[13], t2[13] = e, e = t2[11], t2[11] = t2[14], t2[14] = e, this;
    }
    setPosition(t2, e, n) {
      const i = this.elements;
      return t2.isVector3 ? (i[12] = t2.x, i[13] = t2.y, i[14] = t2.z) : (i[12] = t2, i[13] = e, i[14] = n), this;
    }
    invert() {
      const t2 = this.elements, e = t2[0], n = t2[1], i = t2[2], r = t2[3], s = t2[4], a = t2[5], o = t2[6], l2 = t2[7], c2 = t2[8], h2 = t2[9], u2 = t2[10], d2 = t2[11], p2 = t2[12], m = t2[13], f = t2[14], g = t2[15], _ = h2 * f * l2 - m * u2 * l2 + m * o * d2 - a * f * d2 - h2 * o * g + a * u2 * g, v = p2 * u2 * l2 - c2 * f * l2 - p2 * o * d2 + s * f * d2 + c2 * o * g - s * u2 * g, x = c2 * m * l2 - p2 * h2 * l2 + p2 * a * d2 - s * m * d2 - c2 * a * g + s * h2 * g, y = p2 * h2 * o - c2 * m * o - p2 * a * u2 + s * m * u2 + c2 * a * f - s * h2 * f, M2 = e * _ + n * v + i * x + r * y;
      if (0 === M2) return this.set(0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);
      const S = 1 / M2;
      return t2[0] = _ * S, t2[1] = (m * u2 * r - h2 * f * r - m * i * d2 + n * f * d2 + h2 * i * g - n * u2 * g) * S, t2[2] = (a * f * r - m * o * r + m * i * l2 - n * f * l2 - a * i * g + n * o * g) * S, t2[3] = (h2 * o * r - a * u2 * r - h2 * i * l2 + n * u2 * l2 + a * i * d2 - n * o * d2) * S, t2[4] = v * S, t2[5] = (c2 * f * r - p2 * u2 * r + p2 * i * d2 - e * f * d2 - c2 * i * g + e * u2 * g) * S, t2[6] = (p2 * o * r - s * f * r - p2 * i * l2 + e * f * l2 + s * i * g - e * o * g) * S, t2[7] = (s * u2 * r - c2 * o * r + c2 * i * l2 - e * u2 * l2 - s * i * d2 + e * o * d2) * S, t2[8] = x * S, t2[9] = (p2 * h2 * r - c2 * m * r - p2 * n * d2 + e * m * d2 + c2 * n * g - e * h2 * g) * S, t2[10] = (s * m * r - p2 * a * r + p2 * n * l2 - e * m * l2 - s * n * g + e * a * g) * S, t2[11] = (c2 * a * r - s * h2 * r - c2 * n * l2 + e * h2 * l2 + s * n * d2 - e * a * d2) * S, t2[12] = y * S, t2[13] = (c2 * m * i - p2 * h2 * i + p2 * n * u2 - e * m * u2 - c2 * n * f + e * h2 * f) * S, t2[14] = (p2 * a * i - s * m * i - p2 * n * o + e * m * o + s * n * f - e * a * f) * S, t2[15] = (s * h2 * i - c2 * a * i + c2 * n * o - e * h2 * o - s * n * u2 + e * a * u2) * S, this;
    }
    scale(t2) {
      const e = this.elements, n = t2.x, i = t2.y, r = t2.z;
      return e[0] *= n, e[4] *= i, e[8] *= r, e[1] *= n, e[5] *= i, e[9] *= r, e[2] *= n, e[6] *= i, e[10] *= r, e[3] *= n, e[7] *= i, e[11] *= r, this;
    }
    getMaxScaleOnAxis() {
      const t2 = this.elements, e = t2[0] * t2[0] + t2[1] * t2[1] + t2[2] * t2[2], n = t2[4] * t2[4] + t2[5] * t2[5] + t2[6] * t2[6], i = t2[8] * t2[8] + t2[9] * t2[9] + t2[10] * t2[10];
      return Math.sqrt(Math.max(e, n, i));
    }
    makeTranslation(t2, e, n) {
      return t2.isVector3 ? this.set(1, 0, 0, t2.x, 0, 1, 0, t2.y, 0, 0, 1, t2.z, 0, 0, 0, 1) : this.set(1, 0, 0, t2, 0, 1, 0, e, 0, 0, 1, n, 0, 0, 0, 1), this;
    }
    makeRotationX(t2) {
      const e = Math.cos(t2), n = Math.sin(t2);
      return this.set(1, 0, 0, 0, 0, e, -n, 0, 0, n, e, 0, 0, 0, 0, 1), this;
    }
    makeRotationY(t2) {
      const e = Math.cos(t2), n = Math.sin(t2);
      return this.set(e, 0, n, 0, 0, 1, 0, 0, -n, 0, e, 0, 0, 0, 0, 1), this;
    }
    makeRotationZ(t2) {
      const e = Math.cos(t2), n = Math.sin(t2);
      return this.set(e, -n, 0, 0, n, e, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1), this;
    }
    makeRotationAxis(t2, e) {
      const n = Math.cos(e), i = Math.sin(e), r = 1 - n, s = t2.x, a = t2.y, o = t2.z, l2 = r * s, c2 = r * a;
      return this.set(l2 * s + n, l2 * a - i * o, l2 * o + i * a, 0, l2 * a + i * o, c2 * a + n, c2 * o - i * s, 0, l2 * o - i * a, c2 * o + i * s, r * o * o + n, 0, 0, 0, 0, 1), this;
    }
    makeScale(t2, e, n) {
      return this.set(t2, 0, 0, 0, 0, e, 0, 0, 0, 0, n, 0, 0, 0, 0, 1), this;
    }
    makeShear(t2, e, n, i, r, s) {
      return this.set(1, n, r, 0, t2, 1, s, 0, e, i, 1, 0, 0, 0, 0, 1), this;
    }
    compose(t2, e, n) {
      const i = this.elements, r = e._x, s = e._y, a = e._z, o = e._w, l2 = r + r, c2 = s + s, h2 = a + a, u2 = r * l2, d2 = r * c2, p2 = r * h2, m = s * c2, f = s * h2, g = a * h2, _ = o * l2, v = o * c2, x = o * h2, y = n.x, M2 = n.y, S = n.z;
      return i[0] = (1 - (m + g)) * y, i[1] = (d2 + x) * y, i[2] = (p2 - v) * y, i[3] = 0, i[4] = (d2 - x) * M2, i[5] = (1 - (u2 + g)) * M2, i[6] = (f + _) * M2, i[7] = 0, i[8] = (p2 + v) * S, i[9] = (f - _) * S, i[10] = (1 - (u2 + m)) * S, i[11] = 0, i[12] = t2.x, i[13] = t2.y, i[14] = t2.z, i[15] = 1, this;
    }
    decompose(t2, e, n) {
      const i = this.elements;
      let r = hr.set(i[0], i[1], i[2]).length();
      const s = hr.set(i[4], i[5], i[6]).length(), a = hr.set(i[8], i[9], i[10]).length();
      this.determinant() < 0 && (r = -r), t2.x = i[12], t2.y = i[13], t2.z = i[14], ur.copy(this);
      const o = 1 / r, l2 = 1 / s, c2 = 1 / a;
      return ur.elements[0] *= o, ur.elements[1] *= o, ur.elements[2] *= o, ur.elements[4] *= l2, ur.elements[5] *= l2, ur.elements[6] *= l2, ur.elements[8] *= c2, ur.elements[9] *= c2, ur.elements[10] *= c2, e.setFromRotationMatrix(ur), n.x = r, n.y = s, n.z = a, this;
    }
    makePerspective(t2, e, n, i, r, s, a = 2e3) {
      const o = this.elements, l2 = 2 * r / (e - t2), c2 = 2 * r / (n - i), h2 = (e + t2) / (e - t2), u2 = (n + i) / (n - i);
      let d2, p2;
      if (a === Bn) d2 = -(s + r) / (s - r), p2 = -2 * s * r / (s - r);
      else {
        if (a !== zn) throw new Error("THREE.Matrix4.makePerspective(): Invalid coordinate system: " + a);
        d2 = -s / (s - r), p2 = -s * r / (s - r);
      }
      return o[0] = l2, o[4] = 0, o[8] = h2, o[12] = 0, o[1] = 0, o[5] = c2, o[9] = u2, o[13] = 0, o[2] = 0, o[6] = 0, o[10] = d2, o[14] = p2, o[3] = 0, o[7] = 0, o[11] = -1, o[15] = 0, this;
    }
    makeOrthographic(t2, e, n, i, r, s, a = 2e3) {
      const o = this.elements, l2 = 1 / (e - t2), c2 = 1 / (n - i), h2 = 1 / (s - r), u2 = (e + t2) * l2, d2 = (n + i) * c2;
      let p2, m;
      if (a === Bn) p2 = (s + r) * h2, m = -2 * h2;
      else {
        if (a !== zn) throw new Error("THREE.Matrix4.makeOrthographic(): Invalid coordinate system: " + a);
        p2 = r * h2, m = -1 * h2;
      }
      return o[0] = 2 * l2, o[4] = 0, o[8] = 0, o[12] = -u2, o[1] = 0, o[5] = 2 * c2, o[9] = 0, o[13] = -d2, o[2] = 0, o[6] = 0, o[10] = m, o[14] = -p2, o[3] = 0, o[7] = 0, o[11] = 0, o[15] = 1, this;
    }
    equals(t2) {
      const e = this.elements, n = t2.elements;
      for (let t3 = 0; t3 < 16; t3++) if (e[t3] !== n[t3]) return false;
      return true;
    }
    fromArray(t2, e = 0) {
      for (let n = 0; n < 16; n++) this.elements[n] = t2[n + e];
      return this;
    }
    toArray(t2 = [], e = 0) {
      const n = this.elements;
      return t2[e] = n[0], t2[e + 1] = n[1], t2[e + 2] = n[2], t2[e + 3] = n[3], t2[e + 4] = n[4], t2[e + 5] = n[5], t2[e + 6] = n[6], t2[e + 7] = n[7], t2[e + 8] = n[8], t2[e + 9] = n[9], t2[e + 10] = n[10], t2[e + 11] = n[11], t2[e + 12] = n[12], t2[e + 13] = n[13], t2[e + 14] = n[14], t2[e + 15] = n[15], t2;
    }
  };
  var hr = new Ui();
  var ur = new cr();
  var dr = new Ui(0, 0, 0);
  var pr = new Ui(1, 1, 1);
  var mr = new Ui();
  var fr = new Ui();
  var gr = new Ui();
  var _r = new cr();
  var vr = new Ii();
  var xr = class _xr {
    constructor(t2 = 0, e = 0, n = 0, i = _xr.DEFAULT_ORDER) {
      this.isEuler = true, this._x = t2, this._y = e, this._z = n, this._order = i;
    }
    get x() {
      return this._x;
    }
    set x(t2) {
      this._x = t2, this._onChangeCallback();
    }
    get y() {
      return this._y;
    }
    set y(t2) {
      this._y = t2, this._onChangeCallback();
    }
    get z() {
      return this._z;
    }
    set z(t2) {
      this._z = t2, this._onChangeCallback();
    }
    get order() {
      return this._order;
    }
    set order(t2) {
      this._order = t2, this._onChangeCallback();
    }
    set(t2, e, n, i = this._order) {
      return this._x = t2, this._y = e, this._z = n, this._order = i, this._onChangeCallback(), this;
    }
    clone() {
      return new this.constructor(this._x, this._y, this._z, this._order);
    }
    copy(t2) {
      return this._x = t2._x, this._y = t2._y, this._z = t2._z, this._order = t2._order, this._onChangeCallback(), this;
    }
    setFromRotationMatrix(t2, e = this._order, n = true) {
      const i = t2.elements, r = i[0], s = i[4], a = i[8], o = i[1], l2 = i[5], c2 = i[9], h2 = i[2], u2 = i[6], d2 = i[10];
      switch (e) {
        case "XYZ":
          this._y = Math.asin(jn(a, -1, 1)), Math.abs(a) < 0.9999999 ? (this._x = Math.atan2(-c2, d2), this._z = Math.atan2(-s, r)) : (this._x = Math.atan2(u2, l2), this._z = 0);
          break;
        case "YXZ":
          this._x = Math.asin(-jn(c2, -1, 1)), Math.abs(c2) < 0.9999999 ? (this._y = Math.atan2(a, d2), this._z = Math.atan2(o, l2)) : (this._y = Math.atan2(-h2, r), this._z = 0);
          break;
        case "ZXY":
          this._x = Math.asin(jn(u2, -1, 1)), Math.abs(u2) < 0.9999999 ? (this._y = Math.atan2(-h2, d2), this._z = Math.atan2(-s, l2)) : (this._y = 0, this._z = Math.atan2(o, r));
          break;
        case "ZYX":
          this._y = Math.asin(-jn(h2, -1, 1)), Math.abs(h2) < 0.9999999 ? (this._x = Math.atan2(u2, d2), this._z = Math.atan2(o, r)) : (this._x = 0, this._z = Math.atan2(-s, l2));
          break;
        case "YZX":
          this._z = Math.asin(jn(o, -1, 1)), Math.abs(o) < 0.9999999 ? (this._x = Math.atan2(-c2, l2), this._y = Math.atan2(-h2, r)) : (this._x = 0, this._y = Math.atan2(a, d2));
          break;
        case "XZY":
          this._z = Math.asin(-jn(s, -1, 1)), Math.abs(s) < 0.9999999 ? (this._x = Math.atan2(u2, l2), this._y = Math.atan2(a, r)) : (this._x = Math.atan2(-c2, d2), this._y = 0);
          break;
        default:
          console.warn("THREE.Euler: .setFromRotationMatrix() encountered an unknown order: " + e);
      }
      return this._order = e, true === n && this._onChangeCallback(), this;
    }
    setFromQuaternion(t2, e, n) {
      return _r.makeRotationFromQuaternion(t2), this.setFromRotationMatrix(_r, e, n);
    }
    setFromVector3(t2, e = this._order) {
      return this.set(t2.x, t2.y, t2.z, e);
    }
    reorder(t2) {
      return vr.setFromEuler(this), this.setFromQuaternion(vr, t2);
    }
    equals(t2) {
      return t2._x === this._x && t2._y === this._y && t2._z === this._z && t2._order === this._order;
    }
    fromArray(t2) {
      return this._x = t2[0], this._y = t2[1], this._z = t2[2], void 0 !== t2[3] && (this._order = t2[3]), this._onChangeCallback(), this;
    }
    toArray(t2 = [], e = 0) {
      return t2[e] = this._x, t2[e + 1] = this._y, t2[e + 2] = this._z, t2[e + 3] = this._order, t2;
    }
    _onChange(t2) {
      return this._onChangeCallback = t2, this;
    }
    _onChangeCallback() {
    }
    *[Symbol.iterator]() {
      yield this._x, yield this._y, yield this._z, yield this._order;
    }
  };
  xr.DEFAULT_ORDER = "XYZ";
  var yr = class {
    constructor() {
      this.mask = 1;
    }
    set(t2) {
      this.mask = (1 << t2 | 0) >>> 0;
    }
    enable(t2) {
      this.mask |= 1 << t2 | 0;
    }
    enableAll() {
      this.mask = -1;
    }
    toggle(t2) {
      this.mask ^= 1 << t2 | 0;
    }
    disable(t2) {
      this.mask &= ~(1 << t2 | 0);
    }
    disableAll() {
      this.mask = 0;
    }
    test(t2) {
      return 0 != (this.mask & t2.mask);
    }
    isEnabled(t2) {
      return 0 != (this.mask & (1 << t2 | 0));
    }
  };
  var Mr = 0;
  var Sr = new Ui();
  var br = new Ii();
  var Er = new cr();
  var Tr = new Ui();
  var wr = new Ui();
  var Ar = new Ui();
  var Rr = new Ii();
  var Cr = new Ui(1, 0, 0);
  var Pr = new Ui(0, 1, 0);
  var Lr = new Ui(0, 0, 1);
  var Ir = { type: "added" };
  var Ur = { type: "removed" };
  var Nr = class _Nr extends Hn {
    constructor() {
      super(), this.isObject3D = true, Object.defineProperty(this, "id", { value: Mr++ }), this.uuid = Xn(), this.name = "", this.type = "Object3D", this.parent = null, this.children = [], this.up = _Nr.DEFAULT_UP.clone();
      const t2 = new Ui(), e = new xr(), n = new Ii(), i = new Ui(1, 1, 1);
      e._onChange(function() {
        n.setFromEuler(e, false);
      }), n._onChange(function() {
        e.setFromQuaternion(n, void 0, false);
      }), Object.defineProperties(this, { position: { configurable: true, enumerable: true, value: t2 }, rotation: { configurable: true, enumerable: true, value: e }, quaternion: { configurable: true, enumerable: true, value: n }, scale: { configurable: true, enumerable: true, value: i }, modelViewMatrix: { value: new cr() }, normalMatrix: { value: new ei() } }), this.matrix = new cr(), this.matrixWorld = new cr(), this.matrixAutoUpdate = _Nr.DEFAULT_MATRIX_AUTO_UPDATE, this.matrixWorldAutoUpdate = _Nr.DEFAULT_MATRIX_WORLD_AUTO_UPDATE, this.matrixWorldNeedsUpdate = false, this.layers = new yr(), this.visible = true, this.castShadow = false, this.receiveShadow = false, this.frustumCulled = true, this.renderOrder = 0, this.animations = [], this.userData = {};
    }
    onBeforeShadow() {
    }
    onAfterShadow() {
    }
    onBeforeRender() {
    }
    onAfterRender() {
    }
    applyMatrix4(t2) {
      this.matrixAutoUpdate && this.updateMatrix(), this.matrix.premultiply(t2), this.matrix.decompose(this.position, this.quaternion, this.scale);
    }
    applyQuaternion(t2) {
      return this.quaternion.premultiply(t2), this;
    }
    setRotationFromAxisAngle(t2, e) {
      this.quaternion.setFromAxisAngle(t2, e);
    }
    setRotationFromEuler(t2) {
      this.quaternion.setFromEuler(t2, true);
    }
    setRotationFromMatrix(t2) {
      this.quaternion.setFromRotationMatrix(t2);
    }
    setRotationFromQuaternion(t2) {
      this.quaternion.copy(t2);
    }
    rotateOnAxis(t2, e) {
      return br.setFromAxisAngle(t2, e), this.quaternion.multiply(br), this;
    }
    rotateOnWorldAxis(t2, e) {
      return br.setFromAxisAngle(t2, e), this.quaternion.premultiply(br), this;
    }
    rotateX(t2) {
      return this.rotateOnAxis(Cr, t2);
    }
    rotateY(t2) {
      return this.rotateOnAxis(Pr, t2);
    }
    rotateZ(t2) {
      return this.rotateOnAxis(Lr, t2);
    }
    translateOnAxis(t2, e) {
      return Sr.copy(t2).applyQuaternion(this.quaternion), this.position.add(Sr.multiplyScalar(e)), this;
    }
    translateX(t2) {
      return this.translateOnAxis(Cr, t2);
    }
    translateY(t2) {
      return this.translateOnAxis(Pr, t2);
    }
    translateZ(t2) {
      return this.translateOnAxis(Lr, t2);
    }
    localToWorld(t2) {
      return this.updateWorldMatrix(true, false), t2.applyMatrix4(this.matrixWorld);
    }
    worldToLocal(t2) {
      return this.updateWorldMatrix(true, false), t2.applyMatrix4(Er.copy(this.matrixWorld).invert());
    }
    lookAt(t2, e, n) {
      t2.isVector3 ? Tr.copy(t2) : Tr.set(t2, e, n);
      const i = this.parent;
      this.updateWorldMatrix(true, false), wr.setFromMatrixPosition(this.matrixWorld), this.isCamera || this.isLight ? Er.lookAt(wr, Tr, this.up) : Er.lookAt(Tr, wr, this.up), this.quaternion.setFromRotationMatrix(Er), i && (Er.extractRotation(i.matrixWorld), br.setFromRotationMatrix(Er), this.quaternion.premultiply(br.invert()));
    }
    add(t2) {
      if (arguments.length > 1) {
        for (let t3 = 0; t3 < arguments.length; t3++) this.add(arguments[t3]);
        return this;
      }
      return t2 === this ? (console.error("THREE.Object3D.add: object can't be added as a child of itself.", t2), this) : (t2 && t2.isObject3D ? (null !== t2.parent && t2.parent.remove(t2), t2.parent = this, this.children.push(t2), t2.dispatchEvent(Ir)) : console.error("THREE.Object3D.add: object not an instance of THREE.Object3D.", t2), this);
    }
    remove(t2) {
      if (arguments.length > 1) {
        for (let t3 = 0; t3 < arguments.length; t3++) this.remove(arguments[t3]);
        return this;
      }
      const e = this.children.indexOf(t2);
      return -1 !== e && (t2.parent = null, this.children.splice(e, 1), t2.dispatchEvent(Ur)), this;
    }
    removeFromParent() {
      const t2 = this.parent;
      return null !== t2 && t2.remove(this), this;
    }
    clear() {
      return this.remove(...this.children);
    }
    attach(t2) {
      return this.updateWorldMatrix(true, false), Er.copy(this.matrixWorld).invert(), null !== t2.parent && (t2.parent.updateWorldMatrix(true, false), Er.multiply(t2.parent.matrixWorld)), t2.applyMatrix4(Er), this.add(t2), t2.updateWorldMatrix(false, true), this;
    }
    getObjectById(t2) {
      return this.getObjectByProperty("id", t2);
    }
    getObjectByName(t2) {
      return this.getObjectByProperty("name", t2);
    }
    getObjectByProperty(t2, e) {
      if (this[t2] === e) return this;
      for (let n = 0, i = this.children.length; n < i; n++) {
        const i2 = this.children[n].getObjectByProperty(t2, e);
        if (void 0 !== i2) return i2;
      }
    }
    getObjectsByProperty(t2, e, n = []) {
      this[t2] === e && n.push(this);
      const i = this.children;
      for (let r = 0, s = i.length; r < s; r++) i[r].getObjectsByProperty(t2, e, n);
      return n;
    }
    getWorldPosition(t2) {
      return this.updateWorldMatrix(true, false), t2.setFromMatrixPosition(this.matrixWorld);
    }
    getWorldQuaternion(t2) {
      return this.updateWorldMatrix(true, false), this.matrixWorld.decompose(wr, t2, Ar), t2;
    }
    getWorldScale(t2) {
      return this.updateWorldMatrix(true, false), this.matrixWorld.decompose(wr, Rr, t2), t2;
    }
    getWorldDirection(t2) {
      this.updateWorldMatrix(true, false);
      const e = this.matrixWorld.elements;
      return t2.set(e[8], e[9], e[10]).normalize();
    }
    raycast() {
    }
    traverse(t2) {
      t2(this);
      const e = this.children;
      for (let n = 0, i = e.length; n < i; n++) e[n].traverse(t2);
    }
    traverseVisible(t2) {
      if (false === this.visible) return;
      t2(this);
      const e = this.children;
      for (let n = 0, i = e.length; n < i; n++) e[n].traverseVisible(t2);
    }
    traverseAncestors(t2) {
      const e = this.parent;
      null !== e && (t2(e), e.traverseAncestors(t2));
    }
    updateMatrix() {
      this.matrix.compose(this.position, this.quaternion, this.scale), this.matrixWorldNeedsUpdate = true;
    }
    updateMatrixWorld(t2) {
      this.matrixAutoUpdate && this.updateMatrix(), (this.matrixWorldNeedsUpdate || t2) && (null === this.parent ? this.matrixWorld.copy(this.matrix) : this.matrixWorld.multiplyMatrices(this.parent.matrixWorld, this.matrix), this.matrixWorldNeedsUpdate = false, t2 = true);
      const e = this.children;
      for (let n = 0, i = e.length; n < i; n++) {
        const i2 = e[n];
        true !== i2.matrixWorldAutoUpdate && true !== t2 || i2.updateMatrixWorld(t2);
      }
    }
    updateWorldMatrix(t2, e) {
      const n = this.parent;
      if (true === t2 && null !== n && true === n.matrixWorldAutoUpdate && n.updateWorldMatrix(true, false), this.matrixAutoUpdate && this.updateMatrix(), null === this.parent ? this.matrixWorld.copy(this.matrix) : this.matrixWorld.multiplyMatrices(this.parent.matrixWorld, this.matrix), true === e) {
        const t3 = this.children;
        for (let e2 = 0, n2 = t3.length; e2 < n2; e2++) {
          const n3 = t3[e2];
          true === n3.matrixWorldAutoUpdate && n3.updateWorldMatrix(false, true);
        }
      }
    }
    toJSON(t2) {
      const e = void 0 === t2 || "string" == typeof t2, n = {};
      e && (t2 = { geometries: {}, materials: {}, textures: {}, images: {}, shapes: {}, skeletons: {}, animations: {}, nodes: {} }, n.metadata = { version: 4.6, type: "Object", generator: "Object3D.toJSON" });
      const i = {};
      function r(e2, n2) {
        return void 0 === e2[n2.uuid] && (e2[n2.uuid] = n2.toJSON(t2)), n2.uuid;
      }
      if (i.uuid = this.uuid, i.type = this.type, "" !== this.name && (i.name = this.name), true === this.castShadow && (i.castShadow = true), true === this.receiveShadow && (i.receiveShadow = true), false === this.visible && (i.visible = false), false === this.frustumCulled && (i.frustumCulled = false), 0 !== this.renderOrder && (i.renderOrder = this.renderOrder), Object.keys(this.userData).length > 0 && (i.userData = this.userData), i.layers = this.layers.mask, i.matrix = this.matrix.toArray(), i.up = this.up.toArray(), false === this.matrixAutoUpdate && (i.matrixAutoUpdate = false), this.isInstancedMesh && (i.type = "InstancedMesh", i.count = this.count, i.instanceMatrix = this.instanceMatrix.toJSON(), null !== this.instanceColor && (i.instanceColor = this.instanceColor.toJSON())), this.isBatchedMesh && (i.type = "BatchedMesh", i.perObjectFrustumCulled = this.perObjectFrustumCulled, i.sortObjects = this.sortObjects, i.drawRanges = this._drawRanges, i.reservedRanges = this._reservedRanges, i.visibility = this._visibility, i.active = this._active, i.bounds = this._bounds.map((t3) => ({ boxInitialized: t3.boxInitialized, boxMin: t3.box.min.toArray(), boxMax: t3.box.max.toArray(), sphereInitialized: t3.sphereInitialized, sphereRadius: t3.sphere.radius, sphereCenter: t3.sphere.center.toArray() })), i.maxGeometryCount = this._maxGeometryCount, i.maxVertexCount = this._maxVertexCount, i.maxIndexCount = this._maxIndexCount, i.geometryInitialized = this._geometryInitialized, i.geometryCount = this._geometryCount, i.matricesTexture = this._matricesTexture.toJSON(t2), null !== this.boundingSphere && (i.boundingSphere = { center: i.boundingSphere.center.toArray(), radius: i.boundingSphere.radius }), null !== this.boundingBox && (i.boundingBox = { min: i.boundingBox.min.toArray(), max: i.boundingBox.max.toArray() })), this.isScene) this.background && (this.background.isColor ? i.background = this.background.toJSON() : this.background.isTexture && (i.background = this.background.toJSON(t2).uuid)), this.environment && this.environment.isTexture && true !== this.environment.isRenderTargetTexture && (i.environment = this.environment.toJSON(t2).uuid);
      else if (this.isMesh || this.isLine || this.isPoints) {
        i.geometry = r(t2.geometries, this.geometry);
        const e2 = this.geometry.parameters;
        if (void 0 !== e2 && void 0 !== e2.shapes) {
          const n2 = e2.shapes;
          if (Array.isArray(n2)) for (let e3 = 0, i2 = n2.length; e3 < i2; e3++) {
            const i3 = n2[e3];
            r(t2.shapes, i3);
          }
          else r(t2.shapes, n2);
        }
      }
      if (this.isSkinnedMesh && (i.bindMode = this.bindMode, i.bindMatrix = this.bindMatrix.toArray(), void 0 !== this.skeleton && (r(t2.skeletons, this.skeleton), i.skeleton = this.skeleton.uuid)), void 0 !== this.material) if (Array.isArray(this.material)) {
        const e2 = [];
        for (let n2 = 0, i2 = this.material.length; n2 < i2; n2++) e2.push(r(t2.materials, this.material[n2]));
        i.material = e2;
      } else i.material = r(t2.materials, this.material);
      if (this.children.length > 0) {
        i.children = [];
        for (let e2 = 0; e2 < this.children.length; e2++) i.children.push(this.children[e2].toJSON(t2).object);
      }
      if (this.animations.length > 0) {
        i.animations = [];
        for (let e2 = 0; e2 < this.animations.length; e2++) {
          const n2 = this.animations[e2];
          i.animations.push(r(t2.animations, n2));
        }
      }
      if (e) {
        const e2 = s(t2.geometries), i2 = s(t2.materials), r2 = s(t2.textures), a = s(t2.images), o = s(t2.shapes), l2 = s(t2.skeletons), c2 = s(t2.animations), h2 = s(t2.nodes);
        e2.length > 0 && (n.geometries = e2), i2.length > 0 && (n.materials = i2), r2.length > 0 && (n.textures = r2), a.length > 0 && (n.images = a), o.length > 0 && (n.shapes = o), l2.length > 0 && (n.skeletons = l2), c2.length > 0 && (n.animations = c2), h2.length > 0 && (n.nodes = h2);
      }
      return n.object = i, n;
      function s(t3) {
        const e2 = [];
        for (const n2 in t3) {
          const i2 = t3[n2];
          delete i2.metadata, e2.push(i2);
        }
        return e2;
      }
    }
    clone(t2) {
      return new this.constructor().copy(this, t2);
    }
    copy(t2, e = true) {
      if (this.name = t2.name, this.up.copy(t2.up), this.position.copy(t2.position), this.rotation.order = t2.rotation.order, this.quaternion.copy(t2.quaternion), this.scale.copy(t2.scale), this.matrix.copy(t2.matrix), this.matrixWorld.copy(t2.matrixWorld), this.matrixAutoUpdate = t2.matrixAutoUpdate, this.matrixWorldAutoUpdate = t2.matrixWorldAutoUpdate, this.matrixWorldNeedsUpdate = t2.matrixWorldNeedsUpdate, this.layers.mask = t2.layers.mask, this.visible = t2.visible, this.castShadow = t2.castShadow, this.receiveShadow = t2.receiveShadow, this.frustumCulled = t2.frustumCulled, this.renderOrder = t2.renderOrder, this.animations = t2.animations.slice(), this.userData = JSON.parse(JSON.stringify(t2.userData)), true === e) for (let e2 = 0; e2 < t2.children.length; e2++) {
        const n = t2.children[e2];
        this.add(n.clone());
      }
      return this;
    }
  };
  Nr.DEFAULT_UP = new Ui(0, 1, 0), Nr.DEFAULT_MATRIX_AUTO_UPDATE = true, Nr.DEFAULT_MATRIX_WORLD_AUTO_UPDATE = true;
  var Dr = new Ui();
  var Or = new Ui();
  var Fr = new Ui();
  var Br = new Ui();
  var zr = new Ui();
  var Hr = new Ui();
  var Vr = new Ui();
  var kr = new Ui();
  var Gr = new Ui();
  var Wr = new Ui();
  var Xr = false;
  var jr = class _jr {
    constructor(t2 = new Ui(), e = new Ui(), n = new Ui()) {
      this.a = t2, this.b = e, this.c = n;
    }
    static getNormal(t2, e, n, i) {
      i.subVectors(n, e), Dr.subVectors(t2, e), i.cross(Dr);
      const r = i.lengthSq();
      return r > 0 ? i.multiplyScalar(1 / Math.sqrt(r)) : i.set(0, 0, 0);
    }
    static getBarycoord(t2, e, n, i, r) {
      Dr.subVectors(i, e), Or.subVectors(n, e), Fr.subVectors(t2, e);
      const s = Dr.dot(Dr), a = Dr.dot(Or), o = Dr.dot(Fr), l2 = Or.dot(Or), c2 = Or.dot(Fr), h2 = s * l2 - a * a;
      if (0 === h2) return r.set(0, 0, 0), null;
      const u2 = 1 / h2, d2 = (l2 * o - a * c2) * u2, p2 = (s * c2 - a * o) * u2;
      return r.set(1 - d2 - p2, p2, d2);
    }
    static containsPoint(t2, e, n, i) {
      return null !== this.getBarycoord(t2, e, n, i, Br) && (Br.x >= 0 && Br.y >= 0 && Br.x + Br.y <= 1);
    }
    static getUV(t2, e, n, i, r, s, a, o) {
      return false === Xr && (console.warn("THREE.Triangle.getUV() has been renamed to THREE.Triangle.getInterpolation()."), Xr = true), this.getInterpolation(t2, e, n, i, r, s, a, o);
    }
    static getInterpolation(t2, e, n, i, r, s, a, o) {
      return null === this.getBarycoord(t2, e, n, i, Br) ? (o.x = 0, o.y = 0, "z" in o && (o.z = 0), "w" in o && (o.w = 0), null) : (o.setScalar(0), o.addScaledVector(r, Br.x), o.addScaledVector(s, Br.y), o.addScaledVector(a, Br.z), o);
    }
    static isFrontFacing(t2, e, n, i) {
      return Dr.subVectors(n, e), Or.subVectors(t2, e), Dr.cross(Or).dot(i) < 0;
    }
    set(t2, e, n) {
      return this.a.copy(t2), this.b.copy(e), this.c.copy(n), this;
    }
    setFromPointsAndIndices(t2, e, n, i) {
      return this.a.copy(t2[e]), this.b.copy(t2[n]), this.c.copy(t2[i]), this;
    }
    setFromAttributeAndIndices(t2, e, n, i) {
      return this.a.fromBufferAttribute(t2, e), this.b.fromBufferAttribute(t2, n), this.c.fromBufferAttribute(t2, i), this;
    }
    clone() {
      return new this.constructor().copy(this);
    }
    copy(t2) {
      return this.a.copy(t2.a), this.b.copy(t2.b), this.c.copy(t2.c), this;
    }
    getArea() {
      return Dr.subVectors(this.c, this.b), Or.subVectors(this.a, this.b), 0.5 * Dr.cross(Or).length();
    }
    getMidpoint(t2) {
      return t2.addVectors(this.a, this.b).add(this.c).multiplyScalar(1 / 3);
    }
    getNormal(t2) {
      return _jr.getNormal(this.a, this.b, this.c, t2);
    }
    getPlane(t2) {
      return t2.setFromCoplanarPoints(this.a, this.b, this.c);
    }
    getBarycoord(t2, e) {
      return _jr.getBarycoord(t2, this.a, this.b, this.c, e);
    }
    getUV(t2, e, n, i, r) {
      return false === Xr && (console.warn("THREE.Triangle.getUV() has been renamed to THREE.Triangle.getInterpolation()."), Xr = true), _jr.getInterpolation(t2, this.a, this.b, this.c, e, n, i, r);
    }
    getInterpolation(t2, e, n, i, r) {
      return _jr.getInterpolation(t2, this.a, this.b, this.c, e, n, i, r);
    }
    containsPoint(t2) {
      return _jr.containsPoint(t2, this.a, this.b, this.c);
    }
    isFrontFacing(t2) {
      return _jr.isFrontFacing(this.a, this.b, this.c, t2);
    }
    intersectsBox(t2) {
      return t2.intersectsTriangle(this);
    }
    closestPointToPoint(t2, e) {
      const n = this.a, i = this.b, r = this.c;
      let s, a;
      zr.subVectors(i, n), Hr.subVectors(r, n), kr.subVectors(t2, n);
      const o = zr.dot(kr), l2 = Hr.dot(kr);
      if (o <= 0 && l2 <= 0) return e.copy(n);
      Gr.subVectors(t2, i);
      const c2 = zr.dot(Gr), h2 = Hr.dot(Gr);
      if (c2 >= 0 && h2 <= c2) return e.copy(i);
      const u2 = o * h2 - c2 * l2;
      if (u2 <= 0 && o >= 0 && c2 <= 0) return s = o / (o - c2), e.copy(n).addScaledVector(zr, s);
      Wr.subVectors(t2, r);
      const d2 = zr.dot(Wr), p2 = Hr.dot(Wr);
      if (p2 >= 0 && d2 <= p2) return e.copy(r);
      const m = d2 * l2 - o * p2;
      if (m <= 0 && l2 >= 0 && p2 <= 0) return a = l2 / (l2 - p2), e.copy(n).addScaledVector(Hr, a);
      const f = c2 * p2 - d2 * h2;
      if (f <= 0 && h2 - c2 >= 0 && d2 - p2 >= 0) return Vr.subVectors(r, i), a = (h2 - c2) / (h2 - c2 + (d2 - p2)), e.copy(i).addScaledVector(Vr, a);
      const g = 1 / (f + m + u2);
      return s = m * g, a = u2 * g, e.copy(n).addScaledVector(zr, s).addScaledVector(Hr, a);
    }
    equals(t2) {
      return t2.a.equals(this.a) && t2.b.equals(this.b) && t2.c.equals(this.c);
    }
  };
  var qr = { aliceblue: 15792383, antiquewhite: 16444375, aqua: 65535, aquamarine: 8388564, azure: 15794175, beige: 16119260, bisque: 16770244, black: 0, blanchedalmond: 16772045, blue: 255, blueviolet: 9055202, brown: 10824234, burlywood: 14596231, cadetblue: 6266528, chartreuse: 8388352, chocolate: 13789470, coral: 16744272, cornflowerblue: 6591981, cornsilk: 16775388, crimson: 14423100, cyan: 65535, darkblue: 139, darkcyan: 35723, darkgoldenrod: 12092939, darkgray: 11119017, darkgreen: 25600, darkgrey: 11119017, darkkhaki: 12433259, darkmagenta: 9109643, darkolivegreen: 5597999, darkorange: 16747520, darkorchid: 10040012, darkred: 9109504, darksalmon: 15308410, darkseagreen: 9419919, darkslateblue: 4734347, darkslategray: 3100495, darkslategrey: 3100495, darkturquoise: 52945, darkviolet: 9699539, deeppink: 16716947, deepskyblue: 49151, dimgray: 6908265, dimgrey: 6908265, dodgerblue: 2003199, firebrick: 11674146, floralwhite: 16775920, forestgreen: 2263842, fuchsia: 16711935, gainsboro: 14474460, ghostwhite: 16316671, gold: 16766720, goldenrod: 14329120, gray: 8421504, green: 32768, greenyellow: 11403055, grey: 8421504, honeydew: 15794160, hotpink: 16738740, indianred: 13458524, indigo: 4915330, ivory: 16777200, khaki: 15787660, lavender: 15132410, lavenderblush: 16773365, lawngreen: 8190976, lemonchiffon: 16775885, lightblue: 11393254, lightcoral: 15761536, lightcyan: 14745599, lightgoldenrodyellow: 16448210, lightgray: 13882323, lightgreen: 9498256, lightgrey: 13882323, lightpink: 16758465, lightsalmon: 16752762, lightseagreen: 2142890, lightskyblue: 8900346, lightslategray: 7833753, lightslategrey: 7833753, lightsteelblue: 11584734, lightyellow: 16777184, lime: 65280, limegreen: 3329330, linen: 16445670, magenta: 16711935, maroon: 8388608, mediumaquamarine: 6737322, mediumblue: 205, mediumorchid: 12211667, mediumpurple: 9662683, mediumseagreen: 3978097, mediumslateblue: 8087790, mediumspringgreen: 64154, mediumturquoise: 4772300, mediumvioletred: 13047173, midnightblue: 1644912, mintcream: 16121850, mistyrose: 16770273, moccasin: 16770229, navajowhite: 16768685, navy: 128, oldlace: 16643558, olive: 8421376, olivedrab: 7048739, orange: 16753920, orangered: 16729344, orchid: 14315734, palegoldenrod: 15657130, palegreen: 10025880, paleturquoise: 11529966, palevioletred: 14381203, papayawhip: 16773077, peachpuff: 16767673, peru: 13468991, pink: 16761035, plum: 14524637, powderblue: 11591910, purple: 8388736, rebeccapurple: 6697881, red: 16711680, rosybrown: 12357519, royalblue: 4286945, saddlebrown: 9127187, salmon: 16416882, sandybrown: 16032864, seagreen: 3050327, seashell: 16774638, sienna: 10506797, silver: 12632256, skyblue: 8900331, slateblue: 6970061, slategray: 7372944, slategrey: 7372944, snow: 16775930, springgreen: 65407, steelblue: 4620980, tan: 13808780, teal: 32896, thistle: 14204888, tomato: 16737095, turquoise: 4251856, violet: 15631086, wheat: 16113331, white: 16777215, whitesmoke: 16119285, yellow: 16776960, yellowgreen: 10145074 };
  var Yr = { h: 0, s: 0, l: 0 };
  var Zr = { h: 0, s: 0, l: 0 };
  function Jr(t2, e, n) {
    return n < 0 && (n += 1), n > 1 && (n -= 1), n < 1 / 6 ? t2 + 6 * (e - t2) * n : n < 0.5 ? e : n < 2 / 3 ? t2 + 6 * (e - t2) * (2 / 3 - n) : t2;
  }
  var Kr = class {
    constructor(t2, e, n) {
      return this.isColor = true, this.r = 1, this.g = 1, this.b = 1, this.set(t2, e, n);
    }
    set(t2, e, n) {
      if (void 0 === e && void 0 === n) {
        const e2 = t2;
        e2 && e2.isColor ? this.copy(e2) : "number" == typeof e2 ? this.setHex(e2) : "string" == typeof e2 && this.setStyle(e2);
      } else this.setRGB(t2, e, n);
      return this;
    }
    setScalar(t2) {
      return this.r = t2, this.g = t2, this.b = t2, this;
    }
    setHex(t2, e = qe) {
      return t2 = Math.floor(t2), this.r = (t2 >> 16 & 255) / 255, this.g = (t2 >> 8 & 255) / 255, this.b = (255 & t2) / 255, mi.toWorkingColorSpace(this, e), this;
    }
    setRGB(t2, e, n, i = mi.workingColorSpace) {
      return this.r = t2, this.g = e, this.b = n, mi.toWorkingColorSpace(this, i), this;
    }
    setHSL(t2, e, n, i = mi.workingColorSpace) {
      if (t2 = qn(t2, 1), e = jn(e, 0, 1), n = jn(n, 0, 1), 0 === e) this.r = this.g = this.b = n;
      else {
        const i2 = n <= 0.5 ? n * (1 + e) : n + e - n * e, r = 2 * n - i2;
        this.r = Jr(r, i2, t2 + 1 / 3), this.g = Jr(r, i2, t2), this.b = Jr(r, i2, t2 - 1 / 3);
      }
      return mi.toWorkingColorSpace(this, i), this;
    }
    setStyle(t2, e = qe) {
      function n(e2) {
        void 0 !== e2 && parseFloat(e2) < 1 && console.warn("THREE.Color: Alpha component of " + t2 + " will be ignored.");
      }
      let i;
      if (i = /^(\w+)\(([^\)]*)\)/.exec(t2)) {
        let r;
        const s = i[1], a = i[2];
        switch (s) {
          case "rgb":
          case "rgba":
            if (r = /^\s*(\d+)\s*,\s*(\d+)\s*,\s*(\d+)\s*(?:,\s*(\d*\.?\d+)\s*)?$/.exec(a)) return n(r[4]), this.setRGB(Math.min(255, parseInt(r[1], 10)) / 255, Math.min(255, parseInt(r[2], 10)) / 255, Math.min(255, parseInt(r[3], 10)) / 255, e);
            if (r = /^\s*(\d+)\%\s*,\s*(\d+)\%\s*,\s*(\d+)\%\s*(?:,\s*(\d*\.?\d+)\s*)?$/.exec(a)) return n(r[4]), this.setRGB(Math.min(100, parseInt(r[1], 10)) / 100, Math.min(100, parseInt(r[2], 10)) / 100, Math.min(100, parseInt(r[3], 10)) / 100, e);
            break;
          case "hsl":
          case "hsla":
            if (r = /^\s*(\d*\.?\d+)\s*,\s*(\d*\.?\d+)\%\s*,\s*(\d*\.?\d+)\%\s*(?:,\s*(\d*\.?\d+)\s*)?$/.exec(a)) return n(r[4]), this.setHSL(parseFloat(r[1]) / 360, parseFloat(r[2]) / 100, parseFloat(r[3]) / 100, e);
            break;
          default:
            console.warn("THREE.Color: Unknown color model " + t2);
        }
      } else if (i = /^\#([A-Fa-f\d]+)$/.exec(t2)) {
        const n2 = i[1], r = n2.length;
        if (3 === r) return this.setRGB(parseInt(n2.charAt(0), 16) / 15, parseInt(n2.charAt(1), 16) / 15, parseInt(n2.charAt(2), 16) / 15, e);
        if (6 === r) return this.setHex(parseInt(n2, 16), e);
        console.warn("THREE.Color: Invalid hex color " + t2);
      } else if (t2 && t2.length > 0) return this.setColorName(t2, e);
      return this;
    }
    setColorName(t2, e = qe) {
      const n = qr[t2.toLowerCase()];
      return void 0 !== n ? this.setHex(n, e) : console.warn("THREE.Color: Unknown color " + t2), this;
    }
    clone() {
      return new this.constructor(this.r, this.g, this.b);
    }
    copy(t2) {
      return this.r = t2.r, this.g = t2.g, this.b = t2.b, this;
    }
    copySRGBToLinear(t2) {
      return this.r = fi(t2.r), this.g = fi(t2.g), this.b = fi(t2.b), this;
    }
    copyLinearToSRGB(t2) {
      return this.r = gi(t2.r), this.g = gi(t2.g), this.b = gi(t2.b), this;
    }
    convertSRGBToLinear() {
      return this.copySRGBToLinear(this), this;
    }
    convertLinearToSRGB() {
      return this.copyLinearToSRGB(this), this;
    }
    getHex(t2 = qe) {
      return mi.fromWorkingColorSpace($r.copy(this), t2), 65536 * Math.round(jn(255 * $r.r, 0, 255)) + 256 * Math.round(jn(255 * $r.g, 0, 255)) + Math.round(jn(255 * $r.b, 0, 255));
    }
    getHexString(t2 = qe) {
      return ("000000" + this.getHex(t2).toString(16)).slice(-6);
    }
    getHSL(t2, e = mi.workingColorSpace) {
      mi.fromWorkingColorSpace($r.copy(this), e);
      const n = $r.r, i = $r.g, r = $r.b, s = Math.max(n, i, r), a = Math.min(n, i, r);
      let o, l2;
      const c2 = (a + s) / 2;
      if (a === s) o = 0, l2 = 0;
      else {
        const t3 = s - a;
        switch (l2 = c2 <= 0.5 ? t3 / (s + a) : t3 / (2 - s - a), s) {
          case n:
            o = (i - r) / t3 + (i < r ? 6 : 0);
            break;
          case i:
            o = (r - n) / t3 + 2;
            break;
          case r:
            o = (n - i) / t3 + 4;
        }
        o /= 6;
      }
      return t2.h = o, t2.s = l2, t2.l = c2, t2;
    }
    getRGB(t2, e = mi.workingColorSpace) {
      return mi.fromWorkingColorSpace($r.copy(this), e), t2.r = $r.r, t2.g = $r.g, t2.b = $r.b, t2;
    }
    getStyle(t2 = qe) {
      mi.fromWorkingColorSpace($r.copy(this), t2);
      const e = $r.r, n = $r.g, i = $r.b;
      return t2 !== qe ? `color(${t2} ${e.toFixed(3)} ${n.toFixed(3)} ${i.toFixed(3)})` : `rgb(${Math.round(255 * e)},${Math.round(255 * n)},${Math.round(255 * i)})`;
    }
    offsetHSL(t2, e, n) {
      return this.getHSL(Yr), this.setHSL(Yr.h + t2, Yr.s + e, Yr.l + n);
    }
    add(t2) {
      return this.r += t2.r, this.g += t2.g, this.b += t2.b, this;
    }
    addColors(t2, e) {
      return this.r = t2.r + e.r, this.g = t2.g + e.g, this.b = t2.b + e.b, this;
    }
    addScalar(t2) {
      return this.r += t2, this.g += t2, this.b += t2, this;
    }
    sub(t2) {
      return this.r = Math.max(0, this.r - t2.r), this.g = Math.max(0, this.g - t2.g), this.b = Math.max(0, this.b - t2.b), this;
    }
    multiply(t2) {
      return this.r *= t2.r, this.g *= t2.g, this.b *= t2.b, this;
    }
    multiplyScalar(t2) {
      return this.r *= t2, this.g *= t2, this.b *= t2, this;
    }
    lerp(t2, e) {
      return this.r += (t2.r - this.r) * e, this.g += (t2.g - this.g) * e, this.b += (t2.b - this.b) * e, this;
    }
    lerpColors(t2, e, n) {
      return this.r = t2.r + (e.r - t2.r) * n, this.g = t2.g + (e.g - t2.g) * n, this.b = t2.b + (e.b - t2.b) * n, this;
    }
    lerpHSL(t2, e) {
      this.getHSL(Yr), t2.getHSL(Zr);
      const n = Yn(Yr.h, Zr.h, e), i = Yn(Yr.s, Zr.s, e), r = Yn(Yr.l, Zr.l, e);
      return this.setHSL(n, i, r), this;
    }
    setFromVector3(t2) {
      return this.r = t2.x, this.g = t2.y, this.b = t2.z, this;
    }
    applyMatrix3(t2) {
      const e = this.r, n = this.g, i = this.b, r = t2.elements;
      return this.r = r[0] * e + r[3] * n + r[6] * i, this.g = r[1] * e + r[4] * n + r[7] * i, this.b = r[2] * e + r[5] * n + r[8] * i, this;
    }
    equals(t2) {
      return t2.r === this.r && t2.g === this.g && t2.b === this.b;
    }
    fromArray(t2, e = 0) {
      return this.r = t2[e], this.g = t2[e + 1], this.b = t2[e + 2], this;
    }
    toArray(t2 = [], e = 0) {
      return t2[e] = this.r, t2[e + 1] = this.g, t2[e + 2] = this.b, t2;
    }
    fromBufferAttribute(t2, e) {
      return this.r = t2.getX(e), this.g = t2.getY(e), this.b = t2.getZ(e), this;
    }
    toJSON() {
      return this.getHex();
    }
    *[Symbol.iterator]() {
      yield this.r, yield this.g, yield this.b;
    }
  };
  var $r = new Kr();
  Kr.NAMES = qr;
  var Qr = 0;
  var ts = class extends Hn {
    constructor() {
      super(), this.isMaterial = true, Object.defineProperty(this, "id", { value: Qr++ }), this.uuid = Xn(), this.name = "", this.type = "Material", this.blending = 1, this.side = u, this.vertexColors = false, this.opacity = 1, this.transparent = false, this.alphaHash = false, this.blendSrc = P, this.blendDst = L, this.blendEquation = M, this.blendSrcAlpha = null, this.blendDstAlpha = null, this.blendEquationAlpha = null, this.blendColor = new Kr(0, 0, 0), this.blendAlpha = 0, this.depthFunc = 3, this.depthTest = true, this.depthWrite = true, this.stencilWriteMask = 255, this.stencilFunc = 519, this.stencilRef = 0, this.stencilFuncMask = 255, this.stencilFail = nn, this.stencilZFail = nn, this.stencilZPass = nn, this.stencilWrite = false, this.clippingPlanes = null, this.clipIntersection = false, this.clipShadows = false, this.shadowSide = null, this.colorWrite = true, this.precision = null, this.polygonOffset = false, this.polygonOffsetFactor = 0, this.polygonOffsetUnits = 0, this.dithering = false, this.alphaToCoverage = false, this.premultipliedAlpha = false, this.forceSinglePass = false, this.visible = true, this.toneMapped = true, this.userData = {}, this.version = 0, this._alphaTest = 0;
    }
    get alphaTest() {
      return this._alphaTest;
    }
    set alphaTest(t2) {
      this._alphaTest > 0 != t2 > 0 && this.version++, this._alphaTest = t2;
    }
    onBuild() {
    }
    onBeforeRender() {
    }
    onBeforeCompile() {
    }
    customProgramCacheKey() {
      return this.onBeforeCompile.toString();
    }
    setValues(t2) {
      if (void 0 !== t2) for (const e in t2) {
        const n = t2[e];
        if (void 0 === n) {
          console.warn(`THREE.Material: parameter '${e}' has value of undefined.`);
          continue;
        }
        const i = this[e];
        void 0 !== i ? i && i.isColor ? i.set(n) : i && i.isVector3 && n && n.isVector3 ? i.copy(n) : this[e] = n : console.warn(`THREE.Material: '${e}' is not a property of THREE.${this.type}.`);
      }
    }
    toJSON(t2) {
      const e = void 0 === t2 || "string" == typeof t2;
      e && (t2 = { textures: {}, images: {} });
      const n = { metadata: { version: 4.6, type: "Material", generator: "Material.toJSON" } };
      function i(t3) {
        const e2 = [];
        for (const n2 in t3) {
          const i2 = t3[n2];
          delete i2.metadata, e2.push(i2);
        }
        return e2;
      }
      if (n.uuid = this.uuid, n.type = this.type, "" !== this.name && (n.name = this.name), this.color && this.color.isColor && (n.color = this.color.getHex()), void 0 !== this.roughness && (n.roughness = this.roughness), void 0 !== this.metalness && (n.metalness = this.metalness), void 0 !== this.sheen && (n.sheen = this.sheen), this.sheenColor && this.sheenColor.isColor && (n.sheenColor = this.sheenColor.getHex()), void 0 !== this.sheenRoughness && (n.sheenRoughness = this.sheenRoughness), this.emissive && this.emissive.isColor && (n.emissive = this.emissive.getHex()), this.emissiveIntensity && 1 !== this.emissiveIntensity && (n.emissiveIntensity = this.emissiveIntensity), this.specular && this.specular.isColor && (n.specular = this.specular.getHex()), void 0 !== this.specularIntensity && (n.specularIntensity = this.specularIntensity), this.specularColor && this.specularColor.isColor && (n.specularColor = this.specularColor.getHex()), void 0 !== this.shininess && (n.shininess = this.shininess), void 0 !== this.clearcoat && (n.clearcoat = this.clearcoat), void 0 !== this.clearcoatRoughness && (n.clearcoatRoughness = this.clearcoatRoughness), this.clearcoatMap && this.clearcoatMap.isTexture && (n.clearcoatMap = this.clearcoatMap.toJSON(t2).uuid), this.clearcoatRoughnessMap && this.clearcoatRoughnessMap.isTexture && (n.clearcoatRoughnessMap = this.clearcoatRoughnessMap.toJSON(t2).uuid), this.clearcoatNormalMap && this.clearcoatNormalMap.isTexture && (n.clearcoatNormalMap = this.clearcoatNormalMap.toJSON(t2).uuid, n.clearcoatNormalScale = this.clearcoatNormalScale.toArray()), void 0 !== this.iridescence && (n.iridescence = this.iridescence), void 0 !== this.iridescenceIOR && (n.iridescenceIOR = this.iridescenceIOR), void 0 !== this.iridescenceThicknessRange && (n.iridescenceThicknessRange = this.iridescenceThicknessRange), this.iridescenceMap && this.iridescenceMap.isTexture && (n.iridescenceMap = this.iridescenceMap.toJSON(t2).uuid), this.iridescenceThicknessMap && this.iridescenceThicknessMap.isTexture && (n.iridescenceThicknessMap = this.iridescenceThicknessMap.toJSON(t2).uuid), void 0 !== this.anisotropy && (n.anisotropy = this.anisotropy), void 0 !== this.anisotropyRotation && (n.anisotropyRotation = this.anisotropyRotation), this.anisotropyMap && this.anisotropyMap.isTexture && (n.anisotropyMap = this.anisotropyMap.toJSON(t2).uuid), this.map && this.map.isTexture && (n.map = this.map.toJSON(t2).uuid), this.matcap && this.matcap.isTexture && (n.matcap = this.matcap.toJSON(t2).uuid), this.alphaMap && this.alphaMap.isTexture && (n.alphaMap = this.alphaMap.toJSON(t2).uuid), this.lightMap && this.lightMap.isTexture && (n.lightMap = this.lightMap.toJSON(t2).uuid, n.lightMapIntensity = this.lightMapIntensity), this.aoMap && this.aoMap.isTexture && (n.aoMap = this.aoMap.toJSON(t2).uuid, n.aoMapIntensity = this.aoMapIntensity), this.bumpMap && this.bumpMap.isTexture && (n.bumpMap = this.bumpMap.toJSON(t2).uuid, n.bumpScale = this.bumpScale), this.normalMap && this.normalMap.isTexture && (n.normalMap = this.normalMap.toJSON(t2).uuid, n.normalMapType = this.normalMapType, n.normalScale = this.normalScale.toArray()), this.displacementMap && this.displacementMap.isTexture && (n.displacementMap = this.displacementMap.toJSON(t2).uuid, n.displacementScale = this.displacementScale, n.displacementBias = this.displacementBias), this.roughnessMap && this.roughnessMap.isTexture && (n.roughnessMap = this.roughnessMap.toJSON(t2).uuid), this.metalnessMap && this.metalnessMap.isTexture && (n.metalnessMap = this.metalnessMap.toJSON(t2).uuid), this.emissiveMap && this.emissiveMap.isTexture && (n.emissiveMap = this.emissiveMap.toJSON(t2).uuid), this.specularMap && this.specularMap.isTexture && (n.specularMap = this.specularMap.toJSON(t2).uuid), this.specularIntensityMap && this.specularIntensityMap.isTexture && (n.specularIntensityMap = this.specularIntensityMap.toJSON(t2).uuid), this.specularColorMap && this.specularColorMap.isTexture && (n.specularColorMap = this.specularColorMap.toJSON(t2).uuid), this.envMap && this.envMap.isTexture && (n.envMap = this.envMap.toJSON(t2).uuid, void 0 !== this.combine && (n.combine = this.combine)), void 0 !== this.envMapIntensity && (n.envMapIntensity = this.envMapIntensity), void 0 !== this.reflectivity && (n.reflectivity = this.reflectivity), void 0 !== this.refractionRatio && (n.refractionRatio = this.refractionRatio), this.gradientMap && this.gradientMap.isTexture && (n.gradientMap = this.gradientMap.toJSON(t2).uuid), void 0 !== this.transmission && (n.transmission = this.transmission), this.transmissionMap && this.transmissionMap.isTexture && (n.transmissionMap = this.transmissionMap.toJSON(t2).uuid), void 0 !== this.thickness && (n.thickness = this.thickness), this.thicknessMap && this.thicknessMap.isTexture && (n.thicknessMap = this.thicknessMap.toJSON(t2).uuid), void 0 !== this.attenuationDistance && this.attenuationDistance !== 1 / 0 && (n.attenuationDistance = this.attenuationDistance), void 0 !== this.attenuationColor && (n.attenuationColor = this.attenuationColor.getHex()), void 0 !== this.size && (n.size = this.size), null !== this.shadowSide && (n.shadowSide = this.shadowSide), void 0 !== this.sizeAttenuation && (n.sizeAttenuation = this.sizeAttenuation), 1 !== this.blending && (n.blending = this.blending), this.side !== u && (n.side = this.side), true === this.vertexColors && (n.vertexColors = true), this.opacity < 1 && (n.opacity = this.opacity), true === this.transparent && (n.transparent = true), this.blendSrc !== P && (n.blendSrc = this.blendSrc), this.blendDst !== L && (n.blendDst = this.blendDst), this.blendEquation !== M && (n.blendEquation = this.blendEquation), null !== this.blendSrcAlpha && (n.blendSrcAlpha = this.blendSrcAlpha), null !== this.blendDstAlpha && (n.blendDstAlpha = this.blendDstAlpha), null !== this.blendEquationAlpha && (n.blendEquationAlpha = this.blendEquationAlpha), this.blendColor && this.blendColor.isColor && (n.blendColor = this.blendColor.getHex()), 0 !== this.blendAlpha && (n.blendAlpha = this.blendAlpha), 3 !== this.depthFunc && (n.depthFunc = this.depthFunc), false === this.depthTest && (n.depthTest = this.depthTest), false === this.depthWrite && (n.depthWrite = this.depthWrite), false === this.colorWrite && (n.colorWrite = this.colorWrite), 255 !== this.stencilWriteMask && (n.stencilWriteMask = this.stencilWriteMask), 519 !== this.stencilFunc && (n.stencilFunc = this.stencilFunc), 0 !== this.stencilRef && (n.stencilRef = this.stencilRef), 255 !== this.stencilFuncMask && (n.stencilFuncMask = this.stencilFuncMask), this.stencilFail !== nn && (n.stencilFail = this.stencilFail), this.stencilZFail !== nn && (n.stencilZFail = this.stencilZFail), this.stencilZPass !== nn && (n.stencilZPass = this.stencilZPass), true === this.stencilWrite && (n.stencilWrite = this.stencilWrite), void 0 !== this.rotation && 0 !== this.rotation && (n.rotation = this.rotation), true === this.polygonOffset && (n.polygonOffset = true), 0 !== this.polygonOffsetFactor && (n.polygonOffsetFactor = this.polygonOffsetFactor), 0 !== this.polygonOffsetUnits && (n.polygonOffsetUnits = this.polygonOffsetUnits), void 0 !== this.linewidth && 1 !== this.linewidth && (n.linewidth = this.linewidth), void 0 !== this.dashSize && (n.dashSize = this.dashSize), void 0 !== this.gapSize && (n.gapSize = this.gapSize), void 0 !== this.scale && (n.scale = this.scale), true === this.dithering && (n.dithering = true), this.alphaTest > 0 && (n.alphaTest = this.alphaTest), true === this.alphaHash && (n.alphaHash = true), true === this.alphaToCoverage && (n.alphaToCoverage = true), true === this.premultipliedAlpha && (n.premultipliedAlpha = true), true === this.forceSinglePass && (n.forceSinglePass = true), true === this.wireframe && (n.wireframe = true), this.wireframeLinewidth > 1 && (n.wireframeLinewidth = this.wireframeLinewidth), "round" !== this.wireframeLinecap && (n.wireframeLinecap = this.wireframeLinecap), "round" !== this.wireframeLinejoin && (n.wireframeLinejoin = this.wireframeLinejoin), true === this.flatShading && (n.flatShading = true), false === this.visible && (n.visible = false), false === this.toneMapped && (n.toneMapped = false), false === this.fog && (n.fog = false), Object.keys(this.userData).length > 0 && (n.userData = this.userData), e) {
        const e2 = i(t2.textures), r = i(t2.images);
        e2.length > 0 && (n.textures = e2), r.length > 0 && (n.images = r);
      }
      return n;
    }
    clone() {
      return new this.constructor().copy(this);
    }
    copy(t2) {
      this.name = t2.name, this.blending = t2.blending, this.side = t2.side, this.vertexColors = t2.vertexColors, this.opacity = t2.opacity, this.transparent = t2.transparent, this.blendSrc = t2.blendSrc, this.blendDst = t2.blendDst, this.blendEquation = t2.blendEquation, this.blendSrcAlpha = t2.blendSrcAlpha, this.blendDstAlpha = t2.blendDstAlpha, this.blendEquationAlpha = t2.blendEquationAlpha, this.blendColor.copy(t2.blendColor), this.blendAlpha = t2.blendAlpha, this.depthFunc = t2.depthFunc, this.depthTest = t2.depthTest, this.depthWrite = t2.depthWrite, this.stencilWriteMask = t2.stencilWriteMask, this.stencilFunc = t2.stencilFunc, this.stencilRef = t2.stencilRef, this.stencilFuncMask = t2.stencilFuncMask, this.stencilFail = t2.stencilFail, this.stencilZFail = t2.stencilZFail, this.stencilZPass = t2.stencilZPass, this.stencilWrite = t2.stencilWrite;
      const e = t2.clippingPlanes;
      let n = null;
      if (null !== e) {
        const t3 = e.length;
        n = new Array(t3);
        for (let i = 0; i !== t3; ++i) n[i] = e[i].clone();
      }
      return this.clippingPlanes = n, this.clipIntersection = t2.clipIntersection, this.clipShadows = t2.clipShadows, this.shadowSide = t2.shadowSide, this.colorWrite = t2.colorWrite, this.precision = t2.precision, this.polygonOffset = t2.polygonOffset, this.polygonOffsetFactor = t2.polygonOffsetFactor, this.polygonOffsetUnits = t2.polygonOffsetUnits, this.dithering = t2.dithering, this.alphaTest = t2.alphaTest, this.alphaHash = t2.alphaHash, this.alphaToCoverage = t2.alphaToCoverage, this.premultipliedAlpha = t2.premultipliedAlpha, this.forceSinglePass = t2.forceSinglePass, this.visible = t2.visible, this.toneMapped = t2.toneMapped, this.userData = JSON.parse(JSON.stringify(t2.userData)), this;
    }
    dispose() {
      this.dispatchEvent({ type: "dispose" });
    }
    set needsUpdate(t2) {
      true === t2 && this.version++;
    }
  };
  var es = class extends ts {
    constructor(t2) {
      super(), this.isMeshBasicMaterial = true, this.type = "MeshBasicMaterial", this.color = new Kr(16777215), this.map = null, this.lightMap = null, this.lightMapIntensity = 1, this.aoMap = null, this.aoMapIntensity = 1, this.specularMap = null, this.alphaMap = null, this.envMap = null, this.combine = Z, this.reflectivity = 1, this.refractionRatio = 0.98, this.wireframe = false, this.wireframeLinewidth = 1, this.wireframeLinecap = "round", this.wireframeLinejoin = "round", this.fog = true, this.setValues(t2);
    }
    copy(t2) {
      return super.copy(t2), this.color.copy(t2.color), this.map = t2.map, this.lightMap = t2.lightMap, this.lightMapIntensity = t2.lightMapIntensity, this.aoMap = t2.aoMap, this.aoMapIntensity = t2.aoMapIntensity, this.specularMap = t2.specularMap, this.alphaMap = t2.alphaMap, this.envMap = t2.envMap, this.combine = t2.combine, this.reflectivity = t2.reflectivity, this.refractionRatio = t2.refractionRatio, this.wireframe = t2.wireframe, this.wireframeLinewidth = t2.wireframeLinewidth, this.wireframeLinecap = t2.wireframeLinecap, this.wireframeLinejoin = t2.wireframeLinejoin, this.fog = t2.fog, this;
    }
  };
  var ns = is();
  function is() {
    const t2 = new ArrayBuffer(4), e = new Float32Array(t2), n = new Uint32Array(t2), i = new Uint32Array(512), r = new Uint32Array(512);
    for (let t3 = 0; t3 < 256; ++t3) {
      const e2 = t3 - 127;
      e2 < -27 ? (i[t3] = 0, i[256 | t3] = 32768, r[t3] = 24, r[256 | t3] = 24) : e2 < -14 ? (i[t3] = 1024 >> -e2 - 14, i[256 | t3] = 1024 >> -e2 - 14 | 32768, r[t3] = -e2 - 1, r[256 | t3] = -e2 - 1) : e2 <= 15 ? (i[t3] = e2 + 15 << 10, i[256 | t3] = e2 + 15 << 10 | 32768, r[t3] = 13, r[256 | t3] = 13) : e2 < 128 ? (i[t3] = 31744, i[256 | t3] = 64512, r[t3] = 24, r[256 | t3] = 24) : (i[t3] = 31744, i[256 | t3] = 64512, r[t3] = 13, r[256 | t3] = 13);
    }
    const s = new Uint32Array(2048), a = new Uint32Array(64), o = new Uint32Array(64);
    for (let t3 = 1; t3 < 1024; ++t3) {
      let e2 = t3 << 13, n2 = 0;
      for (; 0 == (8388608 & e2); ) e2 <<= 1, n2 -= 8388608;
      e2 &= -8388609, n2 += 947912704, s[t3] = e2 | n2;
    }
    for (let t3 = 1024; t3 < 2048; ++t3) s[t3] = 939524096 + (t3 - 1024 << 13);
    for (let t3 = 1; t3 < 31; ++t3) a[t3] = t3 << 23;
    a[31] = 1199570944, a[32] = 2147483648;
    for (let t3 = 33; t3 < 63; ++t3) a[t3] = 2147483648 + (t3 - 32 << 23);
    a[63] = 3347054592;
    for (let t3 = 1; t3 < 64; ++t3) 32 !== t3 && (o[t3] = 1024);
    return { floatView: e, uint32View: n, baseTable: i, shiftTable: r, mantissaTable: s, exponentTable: a, offsetTable: o };
  }
  var os = new Ui();
  var ls = new ti();
  var cs = class {
    constructor(t2, e, n = false) {
      if (Array.isArray(t2)) throw new TypeError("THREE.BufferAttribute: array should be a Typed Array.");
      this.isBufferAttribute = true, this.name = "", this.array = t2, this.itemSize = e, this.count = void 0 !== t2 ? t2.length / e : 0, this.normalized = n, this.usage = wn, this._updateRange = { offset: 0, count: -1 }, this.updateRanges = [], this.gpuType = It, this.version = 0;
    }
    onUploadCallback() {
    }
    set needsUpdate(t2) {
      true === t2 && this.version++;
    }
    get updateRange() {
      return console.warn("THREE.BufferAttribute: updateRange() is deprecated and will be removed in r169. Use addUpdateRange() instead."), this._updateRange;
    }
    setUsage(t2) {
      return this.usage = t2, this;
    }
    addUpdateRange(t2, e) {
      this.updateRanges.push({ start: t2, count: e });
    }
    clearUpdateRanges() {
      this.updateRanges.length = 0;
    }
    copy(t2) {
      return this.name = t2.name, this.array = new t2.array.constructor(t2.array), this.itemSize = t2.itemSize, this.count = t2.count, this.normalized = t2.normalized, this.usage = t2.usage, this.gpuType = t2.gpuType, this;
    }
    copyAt(t2, e, n) {
      t2 *= this.itemSize, n *= e.itemSize;
      for (let i = 0, r = this.itemSize; i < r; i++) this.array[t2 + i] = e.array[n + i];
      return this;
    }
    copyArray(t2) {
      return this.array.set(t2), this;
    }
    applyMatrix3(t2) {
      if (2 === this.itemSize) for (let e = 0, n = this.count; e < n; e++) ls.fromBufferAttribute(this, e), ls.applyMatrix3(t2), this.setXY(e, ls.x, ls.y);
      else if (3 === this.itemSize) for (let e = 0, n = this.count; e < n; e++) os.fromBufferAttribute(this, e), os.applyMatrix3(t2), this.setXYZ(e, os.x, os.y, os.z);
      return this;
    }
    applyMatrix4(t2) {
      for (let e = 0, n = this.count; e < n; e++) os.fromBufferAttribute(this, e), os.applyMatrix4(t2), this.setXYZ(e, os.x, os.y, os.z);
      return this;
    }
    applyNormalMatrix(t2) {
      for (let e = 0, n = this.count; e < n; e++) os.fromBufferAttribute(this, e), os.applyNormalMatrix(t2), this.setXYZ(e, os.x, os.y, os.z);
      return this;
    }
    transformDirection(t2) {
      for (let e = 0, n = this.count; e < n; e++) os.fromBufferAttribute(this, e), os.transformDirection(t2), this.setXYZ(e, os.x, os.y, os.z);
      return this;
    }
    set(t2, e = 0) {
      return this.array.set(t2, e), this;
    }
    getComponent(t2, e) {
      let n = this.array[t2 * this.itemSize + e];
      return this.normalized && (n = Kn(n, this.array)), n;
    }
    setComponent(t2, e, n) {
      return this.normalized && (n = $n(n, this.array)), this.array[t2 * this.itemSize + e] = n, this;
    }
    getX(t2) {
      let e = this.array[t2 * this.itemSize];
      return this.normalized && (e = Kn(e, this.array)), e;
    }
    setX(t2, e) {
      return this.normalized && (e = $n(e, this.array)), this.array[t2 * this.itemSize] = e, this;
    }
    getY(t2) {
      let e = this.array[t2 * this.itemSize + 1];
      return this.normalized && (e = Kn(e, this.array)), e;
    }
    setY(t2, e) {
      return this.normalized && (e = $n(e, this.array)), this.array[t2 * this.itemSize + 1] = e, this;
    }
    getZ(t2) {
      let e = this.array[t2 * this.itemSize + 2];
      return this.normalized && (e = Kn(e, this.array)), e;
    }
    setZ(t2, e) {
      return this.normalized && (e = $n(e, this.array)), this.array[t2 * this.itemSize + 2] = e, this;
    }
    getW(t2) {
      let e = this.array[t2 * this.itemSize + 3];
      return this.normalized && (e = Kn(e, this.array)), e;
    }
    setW(t2, e) {
      return this.normalized && (e = $n(e, this.array)), this.array[t2 * this.itemSize + 3] = e, this;
    }
    setXY(t2, e, n) {
      return t2 *= this.itemSize, this.normalized && (e = $n(e, this.array), n = $n(n, this.array)), this.array[t2 + 0] = e, this.array[t2 + 1] = n, this;
    }
    setXYZ(t2, e, n, i) {
      return t2 *= this.itemSize, this.normalized && (e = $n(e, this.array), n = $n(n, this.array), i = $n(i, this.array)), this.array[t2 + 0] = e, this.array[t2 + 1] = n, this.array[t2 + 2] = i, this;
    }
    setXYZW(t2, e, n, i, r) {
      return t2 *= this.itemSize, this.normalized && (e = $n(e, this.array), n = $n(n, this.array), i = $n(i, this.array), r = $n(r, this.array)), this.array[t2 + 0] = e, this.array[t2 + 1] = n, this.array[t2 + 2] = i, this.array[t2 + 3] = r, this;
    }
    onUpload(t2) {
      return this.onUploadCallback = t2, this;
    }
    clone() {
      return new this.constructor(this.array, this.itemSize).copy(this);
    }
    toJSON() {
      const t2 = { itemSize: this.itemSize, type: this.array.constructor.name, array: Array.from(this.array), normalized: this.normalized };
      return "" !== this.name && (t2.name = this.name), this.usage !== wn && (t2.usage = this.usage), t2;
    }
  };
  var ms = class extends cs {
    constructor(t2, e, n) {
      super(new Uint16Array(t2), e, n);
    }
  };
  var gs = class extends cs {
    constructor(t2, e, n) {
      super(new Uint32Array(t2), e, n);
    }
  };
  var vs = class extends cs {
    constructor(t2, e, n) {
      super(new Float32Array(t2), e, n);
    }
  };
  var ys = 0;
  var Ms = new cr();
  var Ss = new Nr();
  var bs = new Ui();
  var Es = new Oi();
  var Ts = new Oi();
  var ws = new Ui();
  var As = class _As extends Hn {
    constructor() {
      super(), this.isBufferGeometry = true, Object.defineProperty(this, "id", { value: ys++ }), this.uuid = Xn(), this.name = "", this.type = "BufferGeometry", this.index = null, this.attributes = {}, this.morphAttributes = {}, this.morphTargetsRelative = false, this.groups = [], this.boundingBox = null, this.boundingSphere = null, this.drawRange = { start: 0, count: 1 / 0 }, this.userData = {};
    }
    getIndex() {
      return this.index;
    }
    setIndex(t2) {
      return Array.isArray(t2) ? this.index = new (ii(t2) ? gs : ms)(t2, 1) : this.index = t2, this;
    }
    getAttribute(t2) {
      return this.attributes[t2];
    }
    setAttribute(t2, e) {
      return this.attributes[t2] = e, this;
    }
    deleteAttribute(t2) {
      return delete this.attributes[t2], this;
    }
    hasAttribute(t2) {
      return void 0 !== this.attributes[t2];
    }
    addGroup(t2, e, n = 0) {
      this.groups.push({ start: t2, count: e, materialIndex: n });
    }
    clearGroups() {
      this.groups = [];
    }
    setDrawRange(t2, e) {
      this.drawRange.start = t2, this.drawRange.count = e;
    }
    applyMatrix4(t2) {
      const e = this.attributes.position;
      void 0 !== e && (e.applyMatrix4(t2), e.needsUpdate = true);
      const n = this.attributes.normal;
      if (void 0 !== n) {
        const e2 = new ei().getNormalMatrix(t2);
        n.applyNormalMatrix(e2), n.needsUpdate = true;
      }
      const i = this.attributes.tangent;
      return void 0 !== i && (i.transformDirection(t2), i.needsUpdate = true), null !== this.boundingBox && this.computeBoundingBox(), null !== this.boundingSphere && this.computeBoundingSphere(), this;
    }
    applyQuaternion(t2) {
      return Ms.makeRotationFromQuaternion(t2), this.applyMatrix4(Ms), this;
    }
    rotateX(t2) {
      return Ms.makeRotationX(t2), this.applyMatrix4(Ms), this;
    }
    rotateY(t2) {
      return Ms.makeRotationY(t2), this.applyMatrix4(Ms), this;
    }
    rotateZ(t2) {
      return Ms.makeRotationZ(t2), this.applyMatrix4(Ms), this;
    }
    translate(t2, e, n) {
      return Ms.makeTranslation(t2, e, n), this.applyMatrix4(Ms), this;
    }
    scale(t2, e, n) {
      return Ms.makeScale(t2, e, n), this.applyMatrix4(Ms), this;
    }
    lookAt(t2) {
      return Ss.lookAt(t2), Ss.updateMatrix(), this.applyMatrix4(Ss.matrix), this;
    }
    center() {
      return this.computeBoundingBox(), this.boundingBox.getCenter(bs).negate(), this.translate(bs.x, bs.y, bs.z), this;
    }
    setFromPoints(t2) {
      const e = [];
      for (let n = 0, i = t2.length; n < i; n++) {
        const i2 = t2[n];
        e.push(i2.x, i2.y, i2.z || 0);
      }
      return this.setAttribute("position", new vs(e, 3)), this;
    }
    computeBoundingBox() {
      null === this.boundingBox && (this.boundingBox = new Oi());
      const t2 = this.attributes.position, e = this.morphAttributes.position;
      if (t2 && t2.isGLBufferAttribute) return console.error('THREE.BufferGeometry.computeBoundingBox(): GLBufferAttribute requires a manual bounding box. Alternatively set "mesh.frustumCulled" to "false".', this), void this.boundingBox.set(new Ui(-1 / 0, -1 / 0, -1 / 0), new Ui(1 / 0, 1 / 0, 1 / 0));
      if (void 0 !== t2) {
        if (this.boundingBox.setFromBufferAttribute(t2), e) for (let t3 = 0, n = e.length; t3 < n; t3++) {
          const n2 = e[t3];
          Es.setFromBufferAttribute(n2), this.morphTargetsRelative ? (ws.addVectors(this.boundingBox.min, Es.min), this.boundingBox.expandByPoint(ws), ws.addVectors(this.boundingBox.max, Es.max), this.boundingBox.expandByPoint(ws)) : (this.boundingBox.expandByPoint(Es.min), this.boundingBox.expandByPoint(Es.max));
        }
      } else this.boundingBox.makeEmpty();
      (isNaN(this.boundingBox.min.x) || isNaN(this.boundingBox.min.y) || isNaN(this.boundingBox.min.z)) && console.error('THREE.BufferGeometry.computeBoundingBox(): Computed min/max have NaN values. The "position" attribute is likely to have NaN values.', this);
    }
    computeBoundingSphere() {
      null === this.boundingSphere && (this.boundingSphere = new tr());
      const t2 = this.attributes.position, e = this.morphAttributes.position;
      if (t2 && t2.isGLBufferAttribute) return console.error('THREE.BufferGeometry.computeBoundingSphere(): GLBufferAttribute requires a manual bounding sphere. Alternatively set "mesh.frustumCulled" to "false".', this), void this.boundingSphere.set(new Ui(), 1 / 0);
      if (t2) {
        const n = this.boundingSphere.center;
        if (Es.setFromBufferAttribute(t2), e) for (let t3 = 0, n2 = e.length; t3 < n2; t3++) {
          const n3 = e[t3];
          Ts.setFromBufferAttribute(n3), this.morphTargetsRelative ? (ws.addVectors(Es.min, Ts.min), Es.expandByPoint(ws), ws.addVectors(Es.max, Ts.max), Es.expandByPoint(ws)) : (Es.expandByPoint(Ts.min), Es.expandByPoint(Ts.max));
        }
        Es.getCenter(n);
        let i = 0;
        for (let e2 = 0, r = t2.count; e2 < r; e2++) ws.fromBufferAttribute(t2, e2), i = Math.max(i, n.distanceToSquared(ws));
        if (e) for (let r = 0, s = e.length; r < s; r++) {
          const s2 = e[r], a = this.morphTargetsRelative;
          for (let e2 = 0, r2 = s2.count; e2 < r2; e2++) ws.fromBufferAttribute(s2, e2), a && (bs.fromBufferAttribute(t2, e2), ws.add(bs)), i = Math.max(i, n.distanceToSquared(ws));
        }
        this.boundingSphere.radius = Math.sqrt(i), isNaN(this.boundingSphere.radius) && console.error('THREE.BufferGeometry.computeBoundingSphere(): Computed radius is NaN. The "position" attribute is likely to have NaN values.', this);
      }
    }
    computeTangents() {
      const t2 = this.index, e = this.attributes;
      if (null === t2 || void 0 === e.position || void 0 === e.normal || void 0 === e.uv) return void console.error("THREE.BufferGeometry: .computeTangents() failed. Missing required attributes (index, position, normal or uv)");
      const n = t2.array, i = e.position.array, r = e.normal.array, s = e.uv.array, a = i.length / 3;
      false === this.hasAttribute("tangent") && this.setAttribute("tangent", new cs(new Float32Array(4 * a), 4));
      const o = this.getAttribute("tangent").array, l2 = [], c2 = [];
      for (let t3 = 0; t3 < a; t3++) l2[t3] = new Ui(), c2[t3] = new Ui();
      const h2 = new Ui(), u2 = new Ui(), d2 = new Ui(), p2 = new ti(), m = new ti(), f = new ti(), g = new Ui(), _ = new Ui();
      function v(t3, e2, n2) {
        h2.fromArray(i, 3 * t3), u2.fromArray(i, 3 * e2), d2.fromArray(i, 3 * n2), p2.fromArray(s, 2 * t3), m.fromArray(s, 2 * e2), f.fromArray(s, 2 * n2), u2.sub(h2), d2.sub(h2), m.sub(p2), f.sub(p2);
        const r2 = 1 / (m.x * f.y - f.x * m.y);
        isFinite(r2) && (g.copy(u2).multiplyScalar(f.y).addScaledVector(d2, -m.y).multiplyScalar(r2), _.copy(d2).multiplyScalar(m.x).addScaledVector(u2, -f.x).multiplyScalar(r2), l2[t3].add(g), l2[e2].add(g), l2[n2].add(g), c2[t3].add(_), c2[e2].add(_), c2[n2].add(_));
      }
      let x = this.groups;
      0 === x.length && (x = [{ start: 0, count: n.length }]);
      for (let t3 = 0, e2 = x.length; t3 < e2; ++t3) {
        const e3 = x[t3], i2 = e3.start;
        for (let t4 = i2, r2 = i2 + e3.count; t4 < r2; t4 += 3) v(n[t4 + 0], n[t4 + 1], n[t4 + 2]);
      }
      const y = new Ui(), M2 = new Ui(), S = new Ui(), b = new Ui();
      function E(t3) {
        S.fromArray(r, 3 * t3), b.copy(S);
        const e2 = l2[t3];
        y.copy(e2), y.sub(S.multiplyScalar(S.dot(e2))).normalize(), M2.crossVectors(b, e2);
        const n2 = M2.dot(c2[t3]) < 0 ? -1 : 1;
        o[4 * t3] = y.x, o[4 * t3 + 1] = y.y, o[4 * t3 + 2] = y.z, o[4 * t3 + 3] = n2;
      }
      for (let t3 = 0, e2 = x.length; t3 < e2; ++t3) {
        const e3 = x[t3], i2 = e3.start;
        for (let t4 = i2, r2 = i2 + e3.count; t4 < r2; t4 += 3) E(n[t4 + 0]), E(n[t4 + 1]), E(n[t4 + 2]);
      }
    }
    computeVertexNormals() {
      const t2 = this.index, e = this.getAttribute("position");
      if (void 0 !== e) {
        let n = this.getAttribute("normal");
        if (void 0 === n) n = new cs(new Float32Array(3 * e.count), 3), this.setAttribute("normal", n);
        else for (let t3 = 0, e2 = n.count; t3 < e2; t3++) n.setXYZ(t3, 0, 0, 0);
        const i = new Ui(), r = new Ui(), s = new Ui(), a = new Ui(), o = new Ui(), l2 = new Ui(), c2 = new Ui(), h2 = new Ui();
        if (t2) for (let u2 = 0, d2 = t2.count; u2 < d2; u2 += 3) {
          const d3 = t2.getX(u2 + 0), p2 = t2.getX(u2 + 1), m = t2.getX(u2 + 2);
          i.fromBufferAttribute(e, d3), r.fromBufferAttribute(e, p2), s.fromBufferAttribute(e, m), c2.subVectors(s, r), h2.subVectors(i, r), c2.cross(h2), a.fromBufferAttribute(n, d3), o.fromBufferAttribute(n, p2), l2.fromBufferAttribute(n, m), a.add(c2), o.add(c2), l2.add(c2), n.setXYZ(d3, a.x, a.y, a.z), n.setXYZ(p2, o.x, o.y, o.z), n.setXYZ(m, l2.x, l2.y, l2.z);
        }
        else for (let t3 = 0, a2 = e.count; t3 < a2; t3 += 3) i.fromBufferAttribute(e, t3 + 0), r.fromBufferAttribute(e, t3 + 1), s.fromBufferAttribute(e, t3 + 2), c2.subVectors(s, r), h2.subVectors(i, r), c2.cross(h2), n.setXYZ(t3 + 0, c2.x, c2.y, c2.z), n.setXYZ(t3 + 1, c2.x, c2.y, c2.z), n.setXYZ(t3 + 2, c2.x, c2.y, c2.z);
        this.normalizeNormals(), n.needsUpdate = true;
      }
    }
    normalizeNormals() {
      const t2 = this.attributes.normal;
      for (let e = 0, n = t2.count; e < n; e++) ws.fromBufferAttribute(t2, e), ws.normalize(), t2.setXYZ(e, ws.x, ws.y, ws.z);
    }
    toNonIndexed() {
      function t2(t3, e2) {
        const n2 = t3.array, i2 = t3.itemSize, r2 = t3.normalized, s2 = new n2.constructor(e2.length * i2);
        let a = 0, o = 0;
        for (let r3 = 0, l2 = e2.length; r3 < l2; r3++) {
          a = t3.isInterleavedBufferAttribute ? e2[r3] * t3.data.stride + t3.offset : e2[r3] * i2;
          for (let t4 = 0; t4 < i2; t4++) s2[o++] = n2[a++];
        }
        return new cs(s2, i2, r2);
      }
      if (null === this.index) return console.warn("THREE.BufferGeometry.toNonIndexed(): BufferGeometry is already non-indexed."), this;
      const e = new _As(), n = this.index.array, i = this.attributes;
      for (const r2 in i) {
        const s2 = t2(i[r2], n);
        e.setAttribute(r2, s2);
      }
      const r = this.morphAttributes;
      for (const i2 in r) {
        const s2 = [], a = r[i2];
        for (let e2 = 0, i3 = a.length; e2 < i3; e2++) {
          const i4 = t2(a[e2], n);
          s2.push(i4);
        }
        e.morphAttributes[i2] = s2;
      }
      e.morphTargetsRelative = this.morphTargetsRelative;
      const s = this.groups;
      for (let t3 = 0, n2 = s.length; t3 < n2; t3++) {
        const n3 = s[t3];
        e.addGroup(n3.start, n3.count, n3.materialIndex);
      }
      return e;
    }
    toJSON() {
      const t2 = { metadata: { version: 4.6, type: "BufferGeometry", generator: "BufferGeometry.toJSON" } };
      if (t2.uuid = this.uuid, t2.type = this.type, "" !== this.name && (t2.name = this.name), Object.keys(this.userData).length > 0 && (t2.userData = this.userData), void 0 !== this.parameters) {
        const e2 = this.parameters;
        for (const n2 in e2) void 0 !== e2[n2] && (t2[n2] = e2[n2]);
        return t2;
      }
      t2.data = { attributes: {} };
      const e = this.index;
      null !== e && (t2.data.index = { type: e.array.constructor.name, array: Array.prototype.slice.call(e.array) });
      const n = this.attributes;
      for (const e2 in n) {
        const i2 = n[e2];
        t2.data.attributes[e2] = i2.toJSON(t2.data);
      }
      const i = {};
      let r = false;
      for (const e2 in this.morphAttributes) {
        const n2 = this.morphAttributes[e2], s2 = [];
        for (let e3 = 0, i2 = n2.length; e3 < i2; e3++) {
          const i3 = n2[e3];
          s2.push(i3.toJSON(t2.data));
        }
        s2.length > 0 && (i[e2] = s2, r = true);
      }
      r && (t2.data.morphAttributes = i, t2.data.morphTargetsRelative = this.morphTargetsRelative);
      const s = this.groups;
      s.length > 0 && (t2.data.groups = JSON.parse(JSON.stringify(s)));
      const a = this.boundingSphere;
      return null !== a && (t2.data.boundingSphere = { center: a.center.toArray(), radius: a.radius }), t2;
    }
    clone() {
      return new this.constructor().copy(this);
    }
    copy(t2) {
      this.index = null, this.attributes = {}, this.morphAttributes = {}, this.groups = [], this.boundingBox = null, this.boundingSphere = null;
      const e = {};
      this.name = t2.name;
      const n = t2.index;
      null !== n && this.setIndex(n.clone(e));
      const i = t2.attributes;
      for (const t3 in i) {
        const n2 = i[t3];
        this.setAttribute(t3, n2.clone(e));
      }
      const r = t2.morphAttributes;
      for (const t3 in r) {
        const n2 = [], i2 = r[t3];
        for (let t4 = 0, r2 = i2.length; t4 < r2; t4++) n2.push(i2[t4].clone(e));
        this.morphAttributes[t3] = n2;
      }
      this.morphTargetsRelative = t2.morphTargetsRelative;
      const s = t2.groups;
      for (let t3 = 0, e2 = s.length; t3 < e2; t3++) {
        const e3 = s[t3];
        this.addGroup(e3.start, e3.count, e3.materialIndex);
      }
      const a = t2.boundingBox;
      null !== a && (this.boundingBox = a.clone());
      const o = t2.boundingSphere;
      return null !== o && (this.boundingSphere = o.clone()), this.drawRange.start = t2.drawRange.start, this.drawRange.count = t2.drawRange.count, this.userData = t2.userData, this;
    }
    dispose() {
      this.dispatchEvent({ type: "dispose" });
    }
  };
  var Rs = new cr();
  var Cs = new lr();
  var Ps = new tr();
  var Ls = new Ui();
  var Is = new Ui();
  var Us = new Ui();
  var Ns = new Ui();
  var Ds = new Ui();
  var Os = new Ui();
  var Fs = new ti();
  var Bs = new ti();
  var zs = new ti();
  var Hs = new Ui();
  var Vs = new Ui();
  var ks = new Ui();
  var Gs = new Ui();
  var Ws = new Ui();
  var Xs = class extends Nr {
    constructor(t2 = new As(), e = new es()) {
      super(), this.isMesh = true, this.type = "Mesh", this.geometry = t2, this.material = e, this.updateMorphTargets();
    }
    copy(t2, e) {
      return super.copy(t2, e), void 0 !== t2.morphTargetInfluences && (this.morphTargetInfluences = t2.morphTargetInfluences.slice()), void 0 !== t2.morphTargetDictionary && (this.morphTargetDictionary = Object.assign({}, t2.morphTargetDictionary)), this.material = Array.isArray(t2.material) ? t2.material.slice() : t2.material, this.geometry = t2.geometry, this;
    }
    updateMorphTargets() {
      const t2 = this.geometry.morphAttributes, e = Object.keys(t2);
      if (e.length > 0) {
        const n = t2[e[0]];
        if (void 0 !== n) {
          this.morphTargetInfluences = [], this.morphTargetDictionary = {};
          for (let t3 = 0, e2 = n.length; t3 < e2; t3++) {
            const e3 = n[t3].name || String(t3);
            this.morphTargetInfluences.push(0), this.morphTargetDictionary[e3] = t3;
          }
        }
      }
    }
    getVertexPosition(t2, e) {
      const n = this.geometry, i = n.attributes.position, r = n.morphAttributes.position, s = n.morphTargetsRelative;
      e.fromBufferAttribute(i, t2);
      const a = this.morphTargetInfluences;
      if (r && a) {
        Os.set(0, 0, 0);
        for (let n2 = 0, i2 = r.length; n2 < i2; n2++) {
          const i3 = a[n2], o = r[n2];
          0 !== i3 && (Ds.fromBufferAttribute(o, t2), s ? Os.addScaledVector(Ds, i3) : Os.addScaledVector(Ds.sub(e), i3));
        }
        e.add(Os);
      }
      return e;
    }
    raycast(t2, e) {
      const n = this.geometry, i = this.material, r = this.matrixWorld;
      if (void 0 !== i) {
        if (null === n.boundingSphere && n.computeBoundingSphere(), Ps.copy(n.boundingSphere), Ps.applyMatrix4(r), Cs.copy(t2.ray).recast(t2.near), false === Ps.containsPoint(Cs.origin)) {
          if (null === Cs.intersectSphere(Ps, Ls)) return;
          if (Cs.origin.distanceToSquared(Ls) > (t2.far - t2.near) ** 2) return;
        }
        Rs.copy(r).invert(), Cs.copy(t2.ray).applyMatrix4(Rs), null !== n.boundingBox && false === Cs.intersectsBox(n.boundingBox) || this._computeIntersections(t2, e, Cs);
      }
    }
    _computeIntersections(t2, e, n) {
      let i;
      const r = this.geometry, s = this.material, a = r.index, o = r.attributes.position, l2 = r.attributes.uv, c2 = r.attributes.uv1, h2 = r.attributes.normal, u2 = r.groups, d2 = r.drawRange;
      if (null !== a) if (Array.isArray(s)) for (let r2 = 0, o2 = u2.length; r2 < o2; r2++) {
        const o3 = u2[r2], p2 = s[o3.materialIndex];
        for (let r3 = Math.max(o3.start, d2.start), s2 = Math.min(a.count, Math.min(o3.start + o3.count, d2.start + d2.count)); r3 < s2; r3 += 3) {
          i = js(this, p2, t2, n, l2, c2, h2, a.getX(r3), a.getX(r3 + 1), a.getX(r3 + 2)), i && (i.faceIndex = Math.floor(r3 / 3), i.face.materialIndex = o3.materialIndex, e.push(i));
        }
      }
      else {
        for (let r2 = Math.max(0, d2.start), o2 = Math.min(a.count, d2.start + d2.count); r2 < o2; r2 += 3) {
          i = js(this, s, t2, n, l2, c2, h2, a.getX(r2), a.getX(r2 + 1), a.getX(r2 + 2)), i && (i.faceIndex = Math.floor(r2 / 3), e.push(i));
        }
      }
      else if (void 0 !== o) if (Array.isArray(s)) for (let r2 = 0, a2 = u2.length; r2 < a2; r2++) {
        const a3 = u2[r2], p2 = s[a3.materialIndex];
        for (let r3 = Math.max(a3.start, d2.start), s2 = Math.min(o.count, Math.min(a3.start + a3.count, d2.start + d2.count)); r3 < s2; r3 += 3) {
          i = js(this, p2, t2, n, l2, c2, h2, r3, r3 + 1, r3 + 2), i && (i.faceIndex = Math.floor(r3 / 3), i.face.materialIndex = a3.materialIndex, e.push(i));
        }
      }
      else {
        for (let r2 = Math.max(0, d2.start), a2 = Math.min(o.count, d2.start + d2.count); r2 < a2; r2 += 3) {
          i = js(this, s, t2, n, l2, c2, h2, r2, r2 + 1, r2 + 2), i && (i.faceIndex = Math.floor(r2 / 3), e.push(i));
        }
      }
    }
  };
  function js(t2, e, n, i, r, s, a, o, l2, c2) {
    t2.getVertexPosition(o, Is), t2.getVertexPosition(l2, Us), t2.getVertexPosition(c2, Ns);
    const h2 = function(t3, e2, n2, i2, r2, s2, a2, o2) {
      let l3;
      if (l3 = e2.side === d ? i2.intersectTriangle(a2, s2, r2, true, o2) : i2.intersectTriangle(r2, s2, a2, e2.side === u, o2), null === l3) return null;
      Ws.copy(o2), Ws.applyMatrix4(t3.matrixWorld);
      const c3 = n2.ray.origin.distanceTo(Ws);
      return c3 < n2.near || c3 > n2.far ? null : { distance: c3, point: Ws.clone(), object: t3 };
    }(t2, e, n, i, Is, Us, Ns, Gs);
    if (h2) {
      r && (Fs.fromBufferAttribute(r, o), Bs.fromBufferAttribute(r, l2), zs.fromBufferAttribute(r, c2), h2.uv = jr.getInterpolation(Gs, Is, Us, Ns, Fs, Bs, zs, new ti())), s && (Fs.fromBufferAttribute(s, o), Bs.fromBufferAttribute(s, l2), zs.fromBufferAttribute(s, c2), h2.uv1 = jr.getInterpolation(Gs, Is, Us, Ns, Fs, Bs, zs, new ti()), h2.uv2 = h2.uv1), a && (Hs.fromBufferAttribute(a, o), Vs.fromBufferAttribute(a, l2), ks.fromBufferAttribute(a, c2), h2.normal = jr.getInterpolation(Gs, Is, Us, Ns, Hs, Vs, ks, new Ui()), h2.normal.dot(i.direction) > 0 && h2.normal.multiplyScalar(-1));
      const t3 = { a: o, b: l2, c: c2, normal: new Ui(), materialIndex: 0 };
      jr.getNormal(Is, Us, Ns, t3.normal), h2.face = t3;
    }
    return h2;
  }
  var qs = class _qs extends As {
    constructor(t2 = 1, e = 1, n = 1, i = 1, r = 1, s = 1) {
      super(), this.type = "BoxGeometry", this.parameters = { width: t2, height: e, depth: n, widthSegments: i, heightSegments: r, depthSegments: s };
      const a = this;
      i = Math.floor(i), r = Math.floor(r), s = Math.floor(s);
      const o = [], l2 = [], c2 = [], h2 = [];
      let u2 = 0, d2 = 0;
      function p2(t3, e2, n2, i2, r2, s2, p3, m, f, g, _) {
        const v = s2 / f, x = p3 / g, y = s2 / 2, M2 = p3 / 2, S = m / 2, b = f + 1, E = g + 1;
        let T = 0, w = 0;
        const A = new Ui();
        for (let s3 = 0; s3 < E; s3++) {
          const a2 = s3 * x - M2;
          for (let o2 = 0; o2 < b; o2++) {
            const u3 = o2 * v - y;
            A[t3] = u3 * i2, A[e2] = a2 * r2, A[n2] = S, l2.push(A.x, A.y, A.z), A[t3] = 0, A[e2] = 0, A[n2] = m > 0 ? 1 : -1, c2.push(A.x, A.y, A.z), h2.push(o2 / f), h2.push(1 - s3 / g), T += 1;
          }
        }
        for (let t4 = 0; t4 < g; t4++) for (let e3 = 0; e3 < f; e3++) {
          const n3 = u2 + e3 + b * t4, i3 = u2 + e3 + b * (t4 + 1), r3 = u2 + (e3 + 1) + b * (t4 + 1), s3 = u2 + (e3 + 1) + b * t4;
          o.push(n3, i3, s3), o.push(i3, r3, s3), w += 6;
        }
        a.addGroup(d2, w, _), d2 += w, u2 += T;
      }
      p2("z", "y", "x", -1, -1, n, e, t2, s, r, 0), p2("z", "y", "x", 1, -1, n, e, -t2, s, r, 1), p2("x", "z", "y", 1, 1, t2, n, e, i, s, 2), p2("x", "z", "y", 1, -1, t2, n, -e, i, s, 3), p2("x", "y", "z", 1, -1, t2, e, n, i, r, 4), p2("x", "y", "z", -1, -1, t2, e, -n, i, r, 5), this.setIndex(o), this.setAttribute("position", new vs(l2, 3)), this.setAttribute("normal", new vs(c2, 3)), this.setAttribute("uv", new vs(h2, 2));
    }
    copy(t2) {
      return super.copy(t2), this.parameters = Object.assign({}, t2.parameters), this;
    }
    static fromJSON(t2) {
      return new _qs(t2.width, t2.height, t2.depth, t2.widthSegments, t2.heightSegments, t2.depthSegments);
    }
  };
  function Ys(t2) {
    const e = {};
    for (const n in t2) {
      e[n] = {};
      for (const i in t2[n]) {
        const r = t2[n][i];
        r && (r.isColor || r.isMatrix3 || r.isMatrix4 || r.isVector2 || r.isVector3 || r.isVector4 || r.isTexture || r.isQuaternion) ? r.isRenderTargetTexture ? (console.warn("UniformsUtils: Textures of render targets cannot be cloned via cloneUniforms() or mergeUniforms()."), e[n][i] = null) : e[n][i] = r.clone() : Array.isArray(r) ? e[n][i] = r.slice() : e[n][i] = r;
      }
    }
    return e;
  }
  function Zs(t2) {
    const e = {};
    for (let n = 0; n < t2.length; n++) {
      const i = Ys(t2[n]);
      for (const t3 in i) e[t3] = i[t3];
    }
    return e;
  }
  function Js(t2) {
    return null === t2.getRenderTarget() ? t2.outputColorSpace : mi.workingColorSpace;
  }
  var Ks = { clone: Ys, merge: Zs };
  var $s = class extends ts {
    constructor(t2) {
      super(), this.isShaderMaterial = true, this.type = "ShaderMaterial", this.defines = {}, this.uniforms = {}, this.uniformsGroups = [], this.vertexShader = "void main() {\n	gl_Position = projectionMatrix * modelViewMatrix * vec4( position, 1.0 );\n}", this.fragmentShader = "void main() {\n	gl_FragColor = vec4( 1.0, 0.0, 0.0, 1.0 );\n}", this.linewidth = 1, this.wireframe = false, this.wireframeLinewidth = 1, this.fog = false, this.lights = false, this.clipping = false, this.forceSinglePass = true, this.extensions = { derivatives: false, fragDepth: false, drawBuffers: false, shaderTextureLOD: false, clipCullDistance: false }, this.defaultAttributeValues = { color: [1, 1, 1], uv: [0, 0], uv1: [0, 0] }, this.index0AttributeName = void 0, this.uniformsNeedUpdate = false, this.glslVersion = null, void 0 !== t2 && this.setValues(t2);
    }
    copy(t2) {
      return super.copy(t2), this.fragmentShader = t2.fragmentShader, this.vertexShader = t2.vertexShader, this.uniforms = Ys(t2.uniforms), this.uniformsGroups = function(t3) {
        const e = [];
        for (let n = 0; n < t3.length; n++) e.push(t3[n].clone());
        return e;
      }(t2.uniformsGroups), this.defines = Object.assign({}, t2.defines), this.wireframe = t2.wireframe, this.wireframeLinewidth = t2.wireframeLinewidth, this.fog = t2.fog, this.lights = t2.lights, this.clipping = t2.clipping, this.extensions = Object.assign({}, t2.extensions), this.glslVersion = t2.glslVersion, this;
    }
    toJSON(t2) {
      const e = super.toJSON(t2);
      e.glslVersion = this.glslVersion, e.uniforms = {};
      for (const n2 in this.uniforms) {
        const i = this.uniforms[n2].value;
        i && i.isTexture ? e.uniforms[n2] = { type: "t", value: i.toJSON(t2).uuid } : i && i.isColor ? e.uniforms[n2] = { type: "c", value: i.getHex() } : i && i.isVector2 ? e.uniforms[n2] = { type: "v2", value: i.toArray() } : i && i.isVector3 ? e.uniforms[n2] = { type: "v3", value: i.toArray() } : i && i.isVector4 ? e.uniforms[n2] = { type: "v4", value: i.toArray() } : i && i.isMatrix3 ? e.uniforms[n2] = { type: "m3", value: i.toArray() } : i && i.isMatrix4 ? e.uniforms[n2] = { type: "m4", value: i.toArray() } : e.uniforms[n2] = { value: i };
      }
      Object.keys(this.defines).length > 0 && (e.defines = this.defines), e.vertexShader = this.vertexShader, e.fragmentShader = this.fragmentShader, e.lights = this.lights, e.clipping = this.clipping;
      const n = {};
      for (const t3 in this.extensions) true === this.extensions[t3] && (n[t3] = true);
      return Object.keys(n).length > 0 && (e.extensions = n), e;
    }
  };
  var Qs = class extends Nr {
    constructor() {
      super(), this.isCamera = true, this.type = "Camera", this.matrixWorldInverse = new cr(), this.projectionMatrix = new cr(), this.projectionMatrixInverse = new cr(), this.coordinateSystem = Bn;
    }
    copy(t2, e) {
      return super.copy(t2, e), this.matrixWorldInverse.copy(t2.matrixWorldInverse), this.projectionMatrix.copy(t2.projectionMatrix), this.projectionMatrixInverse.copy(t2.projectionMatrixInverse), this.coordinateSystem = t2.coordinateSystem, this;
    }
    getWorldDirection(t2) {
      return super.getWorldDirection(t2).negate();
    }
    updateMatrixWorld(t2) {
      super.updateMatrixWorld(t2), this.matrixWorldInverse.copy(this.matrixWorld).invert();
    }
    updateWorldMatrix(t2, e) {
      super.updateWorldMatrix(t2, e), this.matrixWorldInverse.copy(this.matrixWorld).invert();
    }
    clone() {
      return new this.constructor().copy(this);
    }
  };
  var ta = class extends Qs {
    constructor(t2 = 50, e = 1, n = 0.1, i = 2e3) {
      super(), this.isPerspectiveCamera = true, this.type = "PerspectiveCamera", this.fov = t2, this.zoom = 1, this.near = n, this.far = i, this.focus = 10, this.aspect = e, this.view = null, this.filmGauge = 35, this.filmOffset = 0, this.updateProjectionMatrix();
    }
    copy(t2, e) {
      return super.copy(t2, e), this.fov = t2.fov, this.zoom = t2.zoom, this.near = t2.near, this.far = t2.far, this.focus = t2.focus, this.aspect = t2.aspect, this.view = null === t2.view ? null : Object.assign({}, t2.view), this.filmGauge = t2.filmGauge, this.filmOffset = t2.filmOffset, this;
    }
    setFocalLength(t2) {
      const e = 0.5 * this.getFilmHeight() / t2;
      this.fov = 2 * Wn * Math.atan(e), this.updateProjectionMatrix();
    }
    getFocalLength() {
      const t2 = Math.tan(0.5 * Gn * this.fov);
      return 0.5 * this.getFilmHeight() / t2;
    }
    getEffectiveFOV() {
      return 2 * Wn * Math.atan(Math.tan(0.5 * Gn * this.fov) / this.zoom);
    }
    getFilmWidth() {
      return this.filmGauge * Math.min(this.aspect, 1);
    }
    getFilmHeight() {
      return this.filmGauge / Math.max(this.aspect, 1);
    }
    setViewOffset(t2, e, n, i, r, s) {
      this.aspect = t2 / e, null === this.view && (this.view = { enabled: true, fullWidth: 1, fullHeight: 1, offsetX: 0, offsetY: 0, width: 1, height: 1 }), this.view.enabled = true, this.view.fullWidth = t2, this.view.fullHeight = e, this.view.offsetX = n, this.view.offsetY = i, this.view.width = r, this.view.height = s, this.updateProjectionMatrix();
    }
    clearViewOffset() {
      null !== this.view && (this.view.enabled = false), this.updateProjectionMatrix();
    }
    updateProjectionMatrix() {
      const t2 = this.near;
      let e = t2 * Math.tan(0.5 * Gn * this.fov) / this.zoom, n = 2 * e, i = this.aspect * n, r = -0.5 * i;
      const s = this.view;
      if (null !== this.view && this.view.enabled) {
        const t3 = s.fullWidth, a2 = s.fullHeight;
        r += s.offsetX * i / t3, e -= s.offsetY * n / a2, i *= s.width / t3, n *= s.height / a2;
      }
      const a = this.filmOffset;
      0 !== a && (r += t2 * a / this.getFilmWidth()), this.projectionMatrix.makePerspective(r, r + i, e, e - n, t2, this.far, this.coordinateSystem), this.projectionMatrixInverse.copy(this.projectionMatrix).invert();
    }
    toJSON(t2) {
      const e = super.toJSON(t2);
      return e.object.fov = this.fov, e.object.zoom = this.zoom, e.object.near = this.near, e.object.far = this.far, e.object.focus = this.focus, e.object.aspect = this.aspect, null !== this.view && (e.object.view = Object.assign({}, this.view)), e.object.filmGauge = this.filmGauge, e.object.filmOffset = this.filmOffset, e;
    }
  };
  var ea = -90;
  var na = class extends Nr {
    constructor(t2, e, n) {
      super(), this.type = "CubeCamera", this.renderTarget = n, this.coordinateSystem = null, this.activeMipmapLevel = 0;
      const i = new ta(ea, 1, t2, e);
      i.layers = this.layers, this.add(i);
      const r = new ta(ea, 1, t2, e);
      r.layers = this.layers, this.add(r);
      const s = new ta(ea, 1, t2, e);
      s.layers = this.layers, this.add(s);
      const a = new ta(ea, 1, t2, e);
      a.layers = this.layers, this.add(a);
      const o = new ta(ea, 1, t2, e);
      o.layers = this.layers, this.add(o);
      const l2 = new ta(ea, 1, t2, e);
      l2.layers = this.layers, this.add(l2);
    }
    updateCoordinateSystem() {
      const t2 = this.coordinateSystem, e = this.children.concat(), [n, i, r, s, a, o] = e;
      for (const t3 of e) this.remove(t3);
      if (t2 === Bn) n.up.set(0, 1, 0), n.lookAt(1, 0, 0), i.up.set(0, 1, 0), i.lookAt(-1, 0, 0), r.up.set(0, 0, -1), r.lookAt(0, 1, 0), s.up.set(0, 0, 1), s.lookAt(0, -1, 0), a.up.set(0, 1, 0), a.lookAt(0, 0, 1), o.up.set(0, 1, 0), o.lookAt(0, 0, -1);
      else {
        if (t2 !== zn) throw new Error("THREE.CubeCamera.updateCoordinateSystem(): Invalid coordinate system: " + t2);
        n.up.set(0, -1, 0), n.lookAt(-1, 0, 0), i.up.set(0, -1, 0), i.lookAt(1, 0, 0), r.up.set(0, 0, 1), r.lookAt(0, 1, 0), s.up.set(0, 0, -1), s.lookAt(0, -1, 0), a.up.set(0, -1, 0), a.lookAt(0, 0, 1), o.up.set(0, -1, 0), o.lookAt(0, 0, -1);
      }
      for (const t3 of e) this.add(t3), t3.updateMatrixWorld();
    }
    update(t2, e) {
      null === this.parent && this.updateMatrixWorld();
      const { renderTarget: n, activeMipmapLevel: i } = this;
      this.coordinateSystem !== t2.coordinateSystem && (this.coordinateSystem = t2.coordinateSystem, this.updateCoordinateSystem());
      const [r, s, a, o, l2, c2] = this.children, h2 = t2.getRenderTarget(), u2 = t2.getActiveCubeFace(), d2 = t2.getActiveMipmapLevel(), p2 = t2.xr.enabled;
      t2.xr.enabled = false;
      const m = n.texture.generateMipmaps;
      n.texture.generateMipmaps = false, t2.setRenderTarget(n, 0, i), t2.render(e, r), t2.setRenderTarget(n, 1, i), t2.render(e, s), t2.setRenderTarget(n, 2, i), t2.render(e, a), t2.setRenderTarget(n, 3, i), t2.render(e, o), t2.setRenderTarget(n, 4, i), t2.render(e, l2), n.texture.generateMipmaps = m, t2.setRenderTarget(n, 5, i), t2.render(e, c2), t2.setRenderTarget(h2, u2, d2), t2.xr.enabled = p2, n.texture.needsPMREMUpdate = true;
    }
  };
  var ia = class extends bi {
    constructor(t2, e, n, i, r, s, a, o, l2, c2) {
      super(t2 = void 0 !== t2 ? t2 : [], e = void 0 !== e ? e : lt, n, i, r, s, a, o, l2, c2), this.isCubeTexture = true, this.flipY = false;
    }
    get images() {
      return this.image;
    }
    set images(t2) {
      this.image = t2;
    }
  };
  var ra = class extends wi {
    constructor(t2 = 1, e = {}) {
      super(t2, t2, e), this.isWebGLCubeRenderTarget = true;
      const n = { width: t2, height: t2, depth: 1 }, i = [n, n, n, n, n, n];
      void 0 !== e.encoding && (ci("THREE.WebGLCubeRenderTarget: option.encoding has been replaced by option.colorSpace."), e.colorSpace = e.encoding === Ve ? qe : je), this.texture = new ia(i, e.mapping, e.wrapS, e.wrapT, e.magFilter, e.minFilter, e.format, e.type, e.anisotropy, e.colorSpace), this.texture.isRenderTargetTexture = true, this.texture.generateMipmaps = void 0 !== e.generateMipmaps && e.generateMipmaps, this.texture.minFilter = void 0 !== e.minFilter ? e.minFilter : Mt;
    }
    fromEquirectangularTexture(t2, e) {
      this.texture.type = e.type, this.texture.colorSpace = e.colorSpace, this.texture.generateMipmaps = e.generateMipmaps, this.texture.minFilter = e.minFilter, this.texture.magFilter = e.magFilter;
      const n = { uniforms: { tEquirect: { value: null } }, vertexShader: "\n\n				varying vec3 vWorldDirection;\n\n				vec3 transformDirection( in vec3 dir, in mat4 matrix ) {\n\n					return normalize( ( matrix * vec4( dir, 0.0 ) ).xyz );\n\n				}\n\n				void main() {\n\n					vWorldDirection = transformDirection( position, modelMatrix );\n\n					#include <begin_vertex>\n					#include <project_vertex>\n\n				}\n			", fragmentShader: "\n\n				uniform sampler2D tEquirect;\n\n				varying vec3 vWorldDirection;\n\n				#include <common>\n\n				void main() {\n\n					vec3 direction = normalize( vWorldDirection );\n\n					vec2 sampleUV = equirectUv( direction );\n\n					gl_FragColor = texture2D( tEquirect, sampleUV );\n\n				}\n			" }, i = new qs(5, 5, 5), r = new $s({ name: "CubemapFromEquirect", uniforms: Ys(n.uniforms), vertexShader: n.vertexShader, fragmentShader: n.fragmentShader, side: d, blending: 0 });
      r.uniforms.tEquirect.value = e;
      const s = new Xs(i, r), a = e.minFilter;
      e.minFilter === Et && (e.minFilter = Mt);
      return new na(1, 10, this).update(t2, s), e.minFilter = a, s.geometry.dispose(), s.material.dispose(), this;
    }
    clear(t2, e, n, i) {
      const r = t2.getRenderTarget();
      for (let r2 = 0; r2 < 6; r2++) t2.setRenderTarget(this, r2), t2.clear(e, n, i);
      t2.setRenderTarget(r);
    }
  };
  var sa = new Ui();
  var aa = new Ui();
  var oa = new ei();
  var la = class {
    constructor(t2 = new Ui(1, 0, 0), e = 0) {
      this.isPlane = true, this.normal = t2, this.constant = e;
    }
    set(t2, e) {
      return this.normal.copy(t2), this.constant = e, this;
    }
    setComponents(t2, e, n, i) {
      return this.normal.set(t2, e, n), this.constant = i, this;
    }
    setFromNormalAndCoplanarPoint(t2, e) {
      return this.normal.copy(t2), this.constant = -e.dot(this.normal), this;
    }
    setFromCoplanarPoints(t2, e, n) {
      const i = sa.subVectors(n, e).cross(aa.subVectors(t2, e)).normalize();
      return this.setFromNormalAndCoplanarPoint(i, t2), this;
    }
    copy(t2) {
      return this.normal.copy(t2.normal), this.constant = t2.constant, this;
    }
    normalize() {
      const t2 = 1 / this.normal.length();
      return this.normal.multiplyScalar(t2), this.constant *= t2, this;
    }
    negate() {
      return this.constant *= -1, this.normal.negate(), this;
    }
    distanceToPoint(t2) {
      return this.normal.dot(t2) + this.constant;
    }
    distanceToSphere(t2) {
      return this.distanceToPoint(t2.center) - t2.radius;
    }
    projectPoint(t2, e) {
      return e.copy(t2).addScaledVector(this.normal, -this.distanceToPoint(t2));
    }
    intersectLine(t2, e) {
      const n = t2.delta(sa), i = this.normal.dot(n);
      if (0 === i) return 0 === this.distanceToPoint(t2.start) ? e.copy(t2.start) : null;
      const r = -(t2.start.dot(this.normal) + this.constant) / i;
      return r < 0 || r > 1 ? null : e.copy(t2.start).addScaledVector(n, r);
    }
    intersectsLine(t2) {
      const e = this.distanceToPoint(t2.start), n = this.distanceToPoint(t2.end);
      return e < 0 && n > 0 || n < 0 && e > 0;
    }
    intersectsBox(t2) {
      return t2.intersectsPlane(this);
    }
    intersectsSphere(t2) {
      return t2.intersectsPlane(this);
    }
    coplanarPoint(t2) {
      return t2.copy(this.normal).multiplyScalar(-this.constant);
    }
    applyMatrix4(t2, e) {
      const n = e || oa.getNormalMatrix(t2), i = this.coplanarPoint(sa).applyMatrix4(t2), r = this.normal.applyMatrix3(n).normalize();
      return this.constant = -i.dot(r), this;
    }
    translate(t2) {
      return this.constant -= t2.dot(this.normal), this;
    }
    equals(t2) {
      return t2.normal.equals(this.normal) && t2.constant === this.constant;
    }
    clone() {
      return new this.constructor().copy(this);
    }
  };
  var ca = new tr();
  var ha = new Ui();
  var ua = class {
    constructor(t2 = new la(), e = new la(), n = new la(), i = new la(), r = new la(), s = new la()) {
      this.planes = [t2, e, n, i, r, s];
    }
    set(t2, e, n, i, r, s) {
      const a = this.planes;
      return a[0].copy(t2), a[1].copy(e), a[2].copy(n), a[3].copy(i), a[4].copy(r), a[5].copy(s), this;
    }
    copy(t2) {
      const e = this.planes;
      for (let n = 0; n < 6; n++) e[n].copy(t2.planes[n]);
      return this;
    }
    setFromProjectionMatrix(t2, e = 2e3) {
      const n = this.planes, i = t2.elements, r = i[0], s = i[1], a = i[2], o = i[3], l2 = i[4], c2 = i[5], h2 = i[6], u2 = i[7], d2 = i[8], p2 = i[9], m = i[10], f = i[11], g = i[12], _ = i[13], v = i[14], x = i[15];
      if (n[0].setComponents(o - r, u2 - l2, f - d2, x - g).normalize(), n[1].setComponents(o + r, u2 + l2, f + d2, x + g).normalize(), n[2].setComponents(o + s, u2 + c2, f + p2, x + _).normalize(), n[3].setComponents(o - s, u2 - c2, f - p2, x - _).normalize(), n[4].setComponents(o - a, u2 - h2, f - m, x - v).normalize(), e === Bn) n[5].setComponents(o + a, u2 + h2, f + m, x + v).normalize();
      else {
        if (e !== zn) throw new Error("THREE.Frustum.setFromProjectionMatrix(): Invalid coordinate system: " + e);
        n[5].setComponents(a, h2, m, v).normalize();
      }
      return this;
    }
    intersectsObject(t2) {
      if (void 0 !== t2.boundingSphere) null === t2.boundingSphere && t2.computeBoundingSphere(), ca.copy(t2.boundingSphere).applyMatrix4(t2.matrixWorld);
      else {
        const e = t2.geometry;
        null === e.boundingSphere && e.computeBoundingSphere(), ca.copy(e.boundingSphere).applyMatrix4(t2.matrixWorld);
      }
      return this.intersectsSphere(ca);
    }
    intersectsSprite(t2) {
      return ca.center.set(0, 0, 0), ca.radius = 0.7071067811865476, ca.applyMatrix4(t2.matrixWorld), this.intersectsSphere(ca);
    }
    intersectsSphere(t2) {
      const e = this.planes, n = t2.center, i = -t2.radius;
      for (let t3 = 0; t3 < 6; t3++) {
        if (e[t3].distanceToPoint(n) < i) return false;
      }
      return true;
    }
    intersectsBox(t2) {
      const e = this.planes;
      for (let n = 0; n < 6; n++) {
        const i = e[n];
        if (ha.x = i.normal.x > 0 ? t2.max.x : t2.min.x, ha.y = i.normal.y > 0 ? t2.max.y : t2.min.y, ha.z = i.normal.z > 0 ? t2.max.z : t2.min.z, i.distanceToPoint(ha) < 0) return false;
      }
      return true;
    }
    containsPoint(t2) {
      const e = this.planes;
      for (let n = 0; n < 6; n++) if (e[n].distanceToPoint(t2) < 0) return false;
      return true;
    }
    clone() {
      return new this.constructor().copy(this);
    }
  };
  function da() {
    let t2 = null, e = false, n = null, i = null;
    function r(e2, s) {
      n(e2, s), i = t2.requestAnimationFrame(r);
    }
    return { start: function() {
      true !== e && null !== n && (i = t2.requestAnimationFrame(r), e = true);
    }, stop: function() {
      t2.cancelAnimationFrame(i), e = false;
    }, setAnimationLoop: function(t3) {
      n = t3;
    }, setContext: function(e2) {
      t2 = e2;
    } };
  }
  function pa(t2, e) {
    const n = e.isWebGL2, i = /* @__PURE__ */ new WeakMap();
    return { get: function(t3) {
      return t3.isInterleavedBufferAttribute && (t3 = t3.data), i.get(t3);
    }, remove: function(e2) {
      e2.isInterleavedBufferAttribute && (e2 = e2.data);
      const n2 = i.get(e2);
      n2 && (t2.deleteBuffer(n2.buffer), i.delete(e2));
    }, update: function(e2, r) {
      if (e2.isGLBufferAttribute) {
        const t3 = i.get(e2);
        return void ((!t3 || t3.version < e2.version) && i.set(e2, { buffer: e2.buffer, type: e2.type, bytesPerElement: e2.elementSize, version: e2.version }));
      }
      e2.isInterleavedBufferAttribute && (e2 = e2.data);
      const s = i.get(e2);
      if (void 0 === s) i.set(e2, function(e3, i2) {
        const r2 = e3.array, s2 = e3.usage, a = r2.byteLength, o = t2.createBuffer();
        let l2;
        if (t2.bindBuffer(i2, o), t2.bufferData(i2, r2, s2), e3.onUploadCallback(), r2 instanceof Float32Array) l2 = t2.FLOAT;
        else if (r2 instanceof Uint16Array) if (e3.isFloat16BufferAttribute) {
          if (!n) throw new Error("THREE.WebGLAttributes: Usage of Float16BufferAttribute requires WebGL2.");
          l2 = t2.HALF_FLOAT;
        } else l2 = t2.UNSIGNED_SHORT;
        else if (r2 instanceof Int16Array) l2 = t2.SHORT;
        else if (r2 instanceof Uint32Array) l2 = t2.UNSIGNED_INT;
        else if (r2 instanceof Int32Array) l2 = t2.INT;
        else if (r2 instanceof Int8Array) l2 = t2.BYTE;
        else if (r2 instanceof Uint8Array) l2 = t2.UNSIGNED_BYTE;
        else {
          if (!(r2 instanceof Uint8ClampedArray)) throw new Error("THREE.WebGLAttributes: Unsupported buffer data format: " + r2);
          l2 = t2.UNSIGNED_BYTE;
        }
        return { buffer: o, type: l2, bytesPerElement: r2.BYTES_PER_ELEMENT, version: e3.version, size: a };
      }(e2, r));
      else if (s.version < e2.version) {
        if (s.size !== e2.array.byteLength) throw new Error("THREE.WebGLAttributes: The size of the buffer attribute's array buffer does not match the original size. Resizing buffer attributes is not supported.");
        !function(e3, i2, r2) {
          const s2 = i2.array, a = i2._updateRange, o = i2.updateRanges;
          if (t2.bindBuffer(r2, e3), -1 === a.count && 0 === o.length && t2.bufferSubData(r2, 0, s2), 0 !== o.length) {
            for (let e4 = 0, i3 = o.length; e4 < i3; e4++) {
              const i4 = o[e4];
              n ? t2.bufferSubData(r2, i4.start * s2.BYTES_PER_ELEMENT, s2, i4.start, i4.count) : t2.bufferSubData(r2, i4.start * s2.BYTES_PER_ELEMENT, s2.subarray(i4.start, i4.start + i4.count));
            }
            i2.clearUpdateRanges();
          }
          -1 !== a.count && (n ? t2.bufferSubData(r2, a.offset * s2.BYTES_PER_ELEMENT, s2, a.offset, a.count) : t2.bufferSubData(r2, a.offset * s2.BYTES_PER_ELEMENT, s2.subarray(a.offset, a.offset + a.count)), a.count = -1), i2.onUploadCallback();
        }(s.buffer, e2, r), s.version = e2.version;
      }
    } };
  }
  var ma = class _ma extends As {
    constructor(t2 = 1, e = 1, n = 1, i = 1) {
      super(), this.type = "PlaneGeometry", this.parameters = { width: t2, height: e, widthSegments: n, heightSegments: i };
      const r = t2 / 2, s = e / 2, a = Math.floor(n), o = Math.floor(i), l2 = a + 1, c2 = o + 1, h2 = t2 / a, u2 = e / o, d2 = [], p2 = [], m = [], f = [];
      for (let t3 = 0; t3 < c2; t3++) {
        const e2 = t3 * u2 - s;
        for (let n2 = 0; n2 < l2; n2++) {
          const i2 = n2 * h2 - r;
          p2.push(i2, -e2, 0), m.push(0, 0, 1), f.push(n2 / a), f.push(1 - t3 / o);
        }
      }
      for (let t3 = 0; t3 < o; t3++) for (let e2 = 0; e2 < a; e2++) {
        const n2 = e2 + l2 * t3, i2 = e2 + l2 * (t3 + 1), r2 = e2 + 1 + l2 * (t3 + 1), s2 = e2 + 1 + l2 * t3;
        d2.push(n2, i2, s2), d2.push(i2, r2, s2);
      }
      this.setIndex(d2), this.setAttribute("position", new vs(p2, 3)), this.setAttribute("normal", new vs(m, 3)), this.setAttribute("uv", new vs(f, 2));
    }
    copy(t2) {
      return super.copy(t2), this.parameters = Object.assign({}, t2.parameters), this;
    }
    static fromJSON(t2) {
      return new _ma(t2.width, t2.height, t2.widthSegments, t2.heightSegments);
    }
  };
  var fa = { alphahash_fragment: "#ifdef USE_ALPHAHASH\n	if ( diffuseColor.a < getAlphaHashThreshold( vPosition ) ) discard;\n#endif", alphahash_pars_fragment: "#ifdef USE_ALPHAHASH\n	const float ALPHA_HASH_SCALE = 0.05;\n	float hash2D( vec2 value ) {\n		return fract( 1.0e4 * sin( 17.0 * value.x + 0.1 * value.y ) * ( 0.1 + abs( sin( 13.0 * value.y + value.x ) ) ) );\n	}\n	float hash3D( vec3 value ) {\n		return hash2D( vec2( hash2D( value.xy ), value.z ) );\n	}\n	float getAlphaHashThreshold( vec3 position ) {\n		float maxDeriv = max(\n			length( dFdx( position.xyz ) ),\n			length( dFdy( position.xyz ) )\n		);\n		float pixScale = 1.0 / ( ALPHA_HASH_SCALE * maxDeriv );\n		vec2 pixScales = vec2(\n			exp2( floor( log2( pixScale ) ) ),\n			exp2( ceil( log2( pixScale ) ) )\n		);\n		vec2 alpha = vec2(\n			hash3D( floor( pixScales.x * position.xyz ) ),\n			hash3D( floor( pixScales.y * position.xyz ) )\n		);\n		float lerpFactor = fract( log2( pixScale ) );\n		float x = ( 1.0 - lerpFactor ) * alpha.x + lerpFactor * alpha.y;\n		float a = min( lerpFactor, 1.0 - lerpFactor );\n		vec3 cases = vec3(\n			x * x / ( 2.0 * a * ( 1.0 - a ) ),\n			( x - 0.5 * a ) / ( 1.0 - a ),\n			1.0 - ( ( 1.0 - x ) * ( 1.0 - x ) / ( 2.0 * a * ( 1.0 - a ) ) )\n		);\n		float threshold = ( x < ( 1.0 - a ) )\n			? ( ( x < a ) ? cases.x : cases.y )\n			: cases.z;\n		return clamp( threshold , 1.0e-6, 1.0 );\n	}\n#endif", alphamap_fragment: "#ifdef USE_ALPHAMAP\n	diffuseColor.a *= texture2D( alphaMap, vAlphaMapUv ).g;\n#endif", alphamap_pars_fragment: "#ifdef USE_ALPHAMAP\n	uniform sampler2D alphaMap;\n#endif", alphatest_fragment: "#ifdef USE_ALPHATEST\n	if ( diffuseColor.a < alphaTest ) discard;\n#endif", alphatest_pars_fragment: "#ifdef USE_ALPHATEST\n	uniform float alphaTest;\n#endif", aomap_fragment: "#ifdef USE_AOMAP\n	float ambientOcclusion = ( texture2D( aoMap, vAoMapUv ).r - 1.0 ) * aoMapIntensity + 1.0;\n	reflectedLight.indirectDiffuse *= ambientOcclusion;\n	#if defined( USE_CLEARCOAT ) \n		clearcoatSpecularIndirect *= ambientOcclusion;\n	#endif\n	#if defined( USE_SHEEN ) \n		sheenSpecularIndirect *= ambientOcclusion;\n	#endif\n	#if defined( USE_ENVMAP ) && defined( STANDARD )\n		float dotNV = saturate( dot( geometryNormal, geometryViewDir ) );\n		reflectedLight.indirectSpecular *= computeSpecularOcclusion( dotNV, ambientOcclusion, material.roughness );\n	#endif\n#endif", aomap_pars_fragment: "#ifdef USE_AOMAP\n	uniform sampler2D aoMap;\n	uniform float aoMapIntensity;\n#endif", batching_pars_vertex: "#ifdef USE_BATCHING\n	attribute float batchId;\n	uniform highp sampler2D batchingTexture;\n	mat4 getBatchingMatrix( const in float i ) {\n		int size = textureSize( batchingTexture, 0 ).x;\n		int j = int( i ) * 4;\n		int x = j % size;\n		int y = j / size;\n		vec4 v1 = texelFetch( batchingTexture, ivec2( x, y ), 0 );\n		vec4 v2 = texelFetch( batchingTexture, ivec2( x + 1, y ), 0 );\n		vec4 v3 = texelFetch( batchingTexture, ivec2( x + 2, y ), 0 );\n		vec4 v4 = texelFetch( batchingTexture, ivec2( x + 3, y ), 0 );\n		return mat4( v1, v2, v3, v4 );\n	}\n#endif", batching_vertex: "#ifdef USE_BATCHING\n	mat4 batchingMatrix = getBatchingMatrix( batchId );\n#endif", begin_vertex: "vec3 transformed = vec3( position );\n#ifdef USE_ALPHAHASH\n	vPosition = vec3( position );\n#endif", beginnormal_vertex: "vec3 objectNormal = vec3( normal );\n#ifdef USE_TANGENT\n	vec3 objectTangent = vec3( tangent.xyz );\n#endif", bsdfs: "float G_BlinnPhong_Implicit( ) {\n	return 0.25;\n}\nfloat D_BlinnPhong( const in float shininess, const in float dotNH ) {\n	return RECIPROCAL_PI * ( shininess * 0.5 + 1.0 ) * pow( dotNH, shininess );\n}\nvec3 BRDF_BlinnPhong( const in vec3 lightDir, const in vec3 viewDir, const in vec3 normal, const in vec3 specularColor, const in float shininess ) {\n	vec3 halfDir = normalize( lightDir + viewDir );\n	float dotNH = saturate( dot( normal, halfDir ) );\n	float dotVH = saturate( dot( viewDir, halfDir ) );\n	vec3 F = F_Schlick( specularColor, 1.0, dotVH );\n	float G = G_BlinnPhong_Implicit( );\n	float D = D_BlinnPhong( shininess, dotNH );\n	return F * ( G * D );\n} // validated", iridescence_fragment: "#ifdef USE_IRIDESCENCE\n	const mat3 XYZ_TO_REC709 = mat3(\n		 3.2404542, -0.9692660,  0.0556434,\n		-1.5371385,  1.8760108, -0.2040259,\n		-0.4985314,  0.0415560,  1.0572252\n	);\n	vec3 Fresnel0ToIor( vec3 fresnel0 ) {\n		vec3 sqrtF0 = sqrt( fresnel0 );\n		return ( vec3( 1.0 ) + sqrtF0 ) / ( vec3( 1.0 ) - sqrtF0 );\n	}\n	vec3 IorToFresnel0( vec3 transmittedIor, float incidentIor ) {\n		return pow2( ( transmittedIor - vec3( incidentIor ) ) / ( transmittedIor + vec3( incidentIor ) ) );\n	}\n	float IorToFresnel0( float transmittedIor, float incidentIor ) {\n		return pow2( ( transmittedIor - incidentIor ) / ( transmittedIor + incidentIor ));\n	}\n	vec3 evalSensitivity( float OPD, vec3 shift ) {\n		float phase = 2.0 * PI * OPD * 1.0e-9;\n		vec3 val = vec3( 5.4856e-13, 4.4201e-13, 5.2481e-13 );\n		vec3 pos = vec3( 1.6810e+06, 1.7953e+06, 2.2084e+06 );\n		vec3 var = vec3( 4.3278e+09, 9.3046e+09, 6.6121e+09 );\n		vec3 xyz = val * sqrt( 2.0 * PI * var ) * cos( pos * phase + shift ) * exp( - pow2( phase ) * var );\n		xyz.x += 9.7470e-14 * sqrt( 2.0 * PI * 4.5282e+09 ) * cos( 2.2399e+06 * phase + shift[ 0 ] ) * exp( - 4.5282e+09 * pow2( phase ) );\n		xyz /= 1.0685e-7;\n		vec3 rgb = XYZ_TO_REC709 * xyz;\n		return rgb;\n	}\n	vec3 evalIridescence( float outsideIOR, float eta2, float cosTheta1, float thinFilmThickness, vec3 baseF0 ) {\n		vec3 I;\n		float iridescenceIOR = mix( outsideIOR, eta2, smoothstep( 0.0, 0.03, thinFilmThickness ) );\n		float sinTheta2Sq = pow2( outsideIOR / iridescenceIOR ) * ( 1.0 - pow2( cosTheta1 ) );\n		float cosTheta2Sq = 1.0 - sinTheta2Sq;\n		if ( cosTheta2Sq < 0.0 ) {\n			return vec3( 1.0 );\n		}\n		float cosTheta2 = sqrt( cosTheta2Sq );\n		float R0 = IorToFresnel0( iridescenceIOR, outsideIOR );\n		float R12 = F_Schlick( R0, 1.0, cosTheta1 );\n		float T121 = 1.0 - R12;\n		float phi12 = 0.0;\n		if ( iridescenceIOR < outsideIOR ) phi12 = PI;\n		float phi21 = PI - phi12;\n		vec3 baseIOR = Fresnel0ToIor( clamp( baseF0, 0.0, 0.9999 ) );		vec3 R1 = IorToFresnel0( baseIOR, iridescenceIOR );\n		vec3 R23 = F_Schlick( R1, 1.0, cosTheta2 );\n		vec3 phi23 = vec3( 0.0 );\n		if ( baseIOR[ 0 ] < iridescenceIOR ) phi23[ 0 ] = PI;\n		if ( baseIOR[ 1 ] < iridescenceIOR ) phi23[ 1 ] = PI;\n		if ( baseIOR[ 2 ] < iridescenceIOR ) phi23[ 2 ] = PI;\n		float OPD = 2.0 * iridescenceIOR * thinFilmThickness * cosTheta2;\n		vec3 phi = vec3( phi21 ) + phi23;\n		vec3 R123 = clamp( R12 * R23, 1e-5, 0.9999 );\n		vec3 r123 = sqrt( R123 );\n		vec3 Rs = pow2( T121 ) * R23 / ( vec3( 1.0 ) - R123 );\n		vec3 C0 = R12 + Rs;\n		I = C0;\n		vec3 Cm = Rs - T121;\n		for ( int m = 1; m <= 2; ++ m ) {\n			Cm *= r123;\n			vec3 Sm = 2.0 * evalSensitivity( float( m ) * OPD, float( m ) * phi );\n			I += Cm * Sm;\n		}\n		return max( I, vec3( 0.0 ) );\n	}\n#endif", bumpmap_pars_fragment: "#ifdef USE_BUMPMAP\n	uniform sampler2D bumpMap;\n	uniform float bumpScale;\n	vec2 dHdxy_fwd() {\n		vec2 dSTdx = dFdx( vBumpMapUv );\n		vec2 dSTdy = dFdy( vBumpMapUv );\n		float Hll = bumpScale * texture2D( bumpMap, vBumpMapUv ).x;\n		float dBx = bumpScale * texture2D( bumpMap, vBumpMapUv + dSTdx ).x - Hll;\n		float dBy = bumpScale * texture2D( bumpMap, vBumpMapUv + dSTdy ).x - Hll;\n		return vec2( dBx, dBy );\n	}\n	vec3 perturbNormalArb( vec3 surf_pos, vec3 surf_norm, vec2 dHdxy, float faceDirection ) {\n		vec3 vSigmaX = normalize( dFdx( surf_pos.xyz ) );\n		vec3 vSigmaY = normalize( dFdy( surf_pos.xyz ) );\n		vec3 vN = surf_norm;\n		vec3 R1 = cross( vSigmaY, vN );\n		vec3 R2 = cross( vN, vSigmaX );\n		float fDet = dot( vSigmaX, R1 ) * faceDirection;\n		vec3 vGrad = sign( fDet ) * ( dHdxy.x * R1 + dHdxy.y * R2 );\n		return normalize( abs( fDet ) * surf_norm - vGrad );\n	}\n#endif", clipping_planes_fragment: "#if NUM_CLIPPING_PLANES > 0\n	vec4 plane;\n	#pragma unroll_loop_start\n	for ( int i = 0; i < UNION_CLIPPING_PLANES; i ++ ) {\n		plane = clippingPlanes[ i ];\n		if ( dot( vClipPosition, plane.xyz ) > plane.w ) discard;\n	}\n	#pragma unroll_loop_end\n	#if UNION_CLIPPING_PLANES < NUM_CLIPPING_PLANES\n		bool clipped = true;\n		#pragma unroll_loop_start\n		for ( int i = UNION_CLIPPING_PLANES; i < NUM_CLIPPING_PLANES; i ++ ) {\n			plane = clippingPlanes[ i ];\n			clipped = ( dot( vClipPosition, plane.xyz ) > plane.w ) && clipped;\n		}\n		#pragma unroll_loop_end\n		if ( clipped ) discard;\n	#endif\n#endif", clipping_planes_pars_fragment: "#if NUM_CLIPPING_PLANES > 0\n	varying vec3 vClipPosition;\n	uniform vec4 clippingPlanes[ NUM_CLIPPING_PLANES ];\n#endif", clipping_planes_pars_vertex: "#if NUM_CLIPPING_PLANES > 0\n	varying vec3 vClipPosition;\n#endif", clipping_planes_vertex: "#if NUM_CLIPPING_PLANES > 0\n	vClipPosition = - mvPosition.xyz;\n#endif", color_fragment: "#if defined( USE_COLOR_ALPHA )\n	diffuseColor *= vColor;\n#elif defined( USE_COLOR )\n	diffuseColor.rgb *= vColor;\n#endif", color_pars_fragment: "#if defined( USE_COLOR_ALPHA )\n	varying vec4 vColor;\n#elif defined( USE_COLOR )\n	varying vec3 vColor;\n#endif", color_pars_vertex: "#if defined( USE_COLOR_ALPHA )\n	varying vec4 vColor;\n#elif defined( USE_COLOR ) || defined( USE_INSTANCING_COLOR )\n	varying vec3 vColor;\n#endif", color_vertex: "#if defined( USE_COLOR_ALPHA )\n	vColor = vec4( 1.0 );\n#elif defined( USE_COLOR ) || defined( USE_INSTANCING_COLOR )\n	vColor = vec3( 1.0 );\n#endif\n#ifdef USE_COLOR\n	vColor *= color;\n#endif\n#ifdef USE_INSTANCING_COLOR\n	vColor.xyz *= instanceColor.xyz;\n#endif", common: "#define PI 3.141592653589793\n#define PI2 6.283185307179586\n#define PI_HALF 1.5707963267948966\n#define RECIPROCAL_PI 0.3183098861837907\n#define RECIPROCAL_PI2 0.15915494309189535\n#define EPSILON 1e-6\n#ifndef saturate\n#define saturate( a ) clamp( a, 0.0, 1.0 )\n#endif\n#define whiteComplement( a ) ( 1.0 - saturate( a ) )\nfloat pow2( const in float x ) { return x*x; }\nvec3 pow2( const in vec3 x ) { return x*x; }\nfloat pow3( const in float x ) { return x*x*x; }\nfloat pow4( const in float x ) { float x2 = x*x; return x2*x2; }\nfloat max3( const in vec3 v ) { return max( max( v.x, v.y ), v.z ); }\nfloat average( const in vec3 v ) { return dot( v, vec3( 0.3333333 ) ); }\nhighp float rand( const in vec2 uv ) {\n	const highp float a = 12.9898, b = 78.233, c = 43758.5453;\n	highp float dt = dot( uv.xy, vec2( a,b ) ), sn = mod( dt, PI );\n	return fract( sin( sn ) * c );\n}\n#ifdef HIGH_PRECISION\n	float precisionSafeLength( vec3 v ) { return length( v ); }\n#else\n	float precisionSafeLength( vec3 v ) {\n		float maxComponent = max3( abs( v ) );\n		return length( v / maxComponent ) * maxComponent;\n	}\n#endif\nstruct IncidentLight {\n	vec3 color;\n	vec3 direction;\n	bool visible;\n};\nstruct ReflectedLight {\n	vec3 directDiffuse;\n	vec3 directSpecular;\n	vec3 indirectDiffuse;\n	vec3 indirectSpecular;\n};\n#ifdef USE_ALPHAHASH\n	varying vec3 vPosition;\n#endif\nvec3 transformDirection( in vec3 dir, in mat4 matrix ) {\n	return normalize( ( matrix * vec4( dir, 0.0 ) ).xyz );\n}\nvec3 inverseTransformDirection( in vec3 dir, in mat4 matrix ) {\n	return normalize( ( vec4( dir, 0.0 ) * matrix ).xyz );\n}\nmat3 transposeMat3( const in mat3 m ) {\n	mat3 tmp;\n	tmp[ 0 ] = vec3( m[ 0 ].x, m[ 1 ].x, m[ 2 ].x );\n	tmp[ 1 ] = vec3( m[ 0 ].y, m[ 1 ].y, m[ 2 ].y );\n	tmp[ 2 ] = vec3( m[ 0 ].z, m[ 1 ].z, m[ 2 ].z );\n	return tmp;\n}\nfloat luminance( const in vec3 rgb ) {\n	const vec3 weights = vec3( 0.2126729, 0.7151522, 0.0721750 );\n	return dot( weights, rgb );\n}\nbool isPerspectiveMatrix( mat4 m ) {\n	return m[ 2 ][ 3 ] == - 1.0;\n}\nvec2 equirectUv( in vec3 dir ) {\n	float u = atan( dir.z, dir.x ) * RECIPROCAL_PI2 + 0.5;\n	float v = asin( clamp( dir.y, - 1.0, 1.0 ) ) * RECIPROCAL_PI + 0.5;\n	return vec2( u, v );\n}\nvec3 BRDF_Lambert( const in vec3 diffuseColor ) {\n	return RECIPROCAL_PI * diffuseColor;\n}\nvec3 F_Schlick( const in vec3 f0, const in float f90, const in float dotVH ) {\n	float fresnel = exp2( ( - 5.55473 * dotVH - 6.98316 ) * dotVH );\n	return f0 * ( 1.0 - fresnel ) + ( f90 * fresnel );\n}\nfloat F_Schlick( const in float f0, const in float f90, const in float dotVH ) {\n	float fresnel = exp2( ( - 5.55473 * dotVH - 6.98316 ) * dotVH );\n	return f0 * ( 1.0 - fresnel ) + ( f90 * fresnel );\n} // validated", cube_uv_reflection_fragment: "#ifdef ENVMAP_TYPE_CUBE_UV\n	#define cubeUV_minMipLevel 4.0\n	#define cubeUV_minTileSize 16.0\n	float getFace( vec3 direction ) {\n		vec3 absDirection = abs( direction );\n		float face = - 1.0;\n		if ( absDirection.x > absDirection.z ) {\n			if ( absDirection.x > absDirection.y )\n				face = direction.x > 0.0 ? 0.0 : 3.0;\n			else\n				face = direction.y > 0.0 ? 1.0 : 4.0;\n		} else {\n			if ( absDirection.z > absDirection.y )\n				face = direction.z > 0.0 ? 2.0 : 5.0;\n			else\n				face = direction.y > 0.0 ? 1.0 : 4.0;\n		}\n		return face;\n	}\n	vec2 getUV( vec3 direction, float face ) {\n		vec2 uv;\n		if ( face == 0.0 ) {\n			uv = vec2( direction.z, direction.y ) / abs( direction.x );\n		} else if ( face == 1.0 ) {\n			uv = vec2( - direction.x, - direction.z ) / abs( direction.y );\n		} else if ( face == 2.0 ) {\n			uv = vec2( - direction.x, direction.y ) / abs( direction.z );\n		} else if ( face == 3.0 ) {\n			uv = vec2( - direction.z, direction.y ) / abs( direction.x );\n		} else if ( face == 4.0 ) {\n			uv = vec2( - direction.x, direction.z ) / abs( direction.y );\n		} else {\n			uv = vec2( direction.x, direction.y ) / abs( direction.z );\n		}\n		return 0.5 * ( uv + 1.0 );\n	}\n	vec3 bilinearCubeUV( sampler2D envMap, vec3 direction, float mipInt ) {\n		float face = getFace( direction );\n		float filterInt = max( cubeUV_minMipLevel - mipInt, 0.0 );\n		mipInt = max( mipInt, cubeUV_minMipLevel );\n		float faceSize = exp2( mipInt );\n		highp vec2 uv = getUV( direction, face ) * ( faceSize - 2.0 ) + 1.0;\n		if ( face > 2.0 ) {\n			uv.y += faceSize;\n			face -= 3.0;\n		}\n		uv.x += face * faceSize;\n		uv.x += filterInt * 3.0 * cubeUV_minTileSize;\n		uv.y += 4.0 * ( exp2( CUBEUV_MAX_MIP ) - faceSize );\n		uv.x *= CUBEUV_TEXEL_WIDTH;\n		uv.y *= CUBEUV_TEXEL_HEIGHT;\n		#ifdef texture2DGradEXT\n			return texture2DGradEXT( envMap, uv, vec2( 0.0 ), vec2( 0.0 ) ).rgb;\n		#else\n			return texture2D( envMap, uv ).rgb;\n		#endif\n	}\n	#define cubeUV_r0 1.0\n	#define cubeUV_m0 - 2.0\n	#define cubeUV_r1 0.8\n	#define cubeUV_m1 - 1.0\n	#define cubeUV_r4 0.4\n	#define cubeUV_m4 2.0\n	#define cubeUV_r5 0.305\n	#define cubeUV_m5 3.0\n	#define cubeUV_r6 0.21\n	#define cubeUV_m6 4.0\n	float roughnessToMip( float roughness ) {\n		float mip = 0.0;\n		if ( roughness >= cubeUV_r1 ) {\n			mip = ( cubeUV_r0 - roughness ) * ( cubeUV_m1 - cubeUV_m0 ) / ( cubeUV_r0 - cubeUV_r1 ) + cubeUV_m0;\n		} else if ( roughness >= cubeUV_r4 ) {\n			mip = ( cubeUV_r1 - roughness ) * ( cubeUV_m4 - cubeUV_m1 ) / ( cubeUV_r1 - cubeUV_r4 ) + cubeUV_m1;\n		} else if ( roughness >= cubeUV_r5 ) {\n			mip = ( cubeUV_r4 - roughness ) * ( cubeUV_m5 - cubeUV_m4 ) / ( cubeUV_r4 - cubeUV_r5 ) + cubeUV_m4;\n		} else if ( roughness >= cubeUV_r6 ) {\n			mip = ( cubeUV_r5 - roughness ) * ( cubeUV_m6 - cubeUV_m5 ) / ( cubeUV_r5 - cubeUV_r6 ) + cubeUV_m5;\n		} else {\n			mip = - 2.0 * log2( 1.16 * roughness );		}\n		return mip;\n	}\n	vec4 textureCubeUV( sampler2D envMap, vec3 sampleDir, float roughness ) {\n		float mip = clamp( roughnessToMip( roughness ), cubeUV_m0, CUBEUV_MAX_MIP );\n		float mipF = fract( mip );\n		float mipInt = floor( mip );\n		vec3 color0 = bilinearCubeUV( envMap, sampleDir, mipInt );\n		if ( mipF == 0.0 ) {\n			return vec4( color0, 1.0 );\n		} else {\n			vec3 color1 = bilinearCubeUV( envMap, sampleDir, mipInt + 1.0 );\n			return vec4( mix( color0, color1, mipF ), 1.0 );\n		}\n	}\n#endif", defaultnormal_vertex: "vec3 transformedNormal = objectNormal;\n#ifdef USE_TANGENT\n	vec3 transformedTangent = objectTangent;\n#endif\n#ifdef USE_BATCHING\n	mat3 bm = mat3( batchingMatrix );\n	transformedNormal /= vec3( dot( bm[ 0 ], bm[ 0 ] ), dot( bm[ 1 ], bm[ 1 ] ), dot( bm[ 2 ], bm[ 2 ] ) );\n	transformedNormal = bm * transformedNormal;\n	#ifdef USE_TANGENT\n		transformedTangent = bm * transformedTangent;\n	#endif\n#endif\n#ifdef USE_INSTANCING\n	mat3 im = mat3( instanceMatrix );\n	transformedNormal /= vec3( dot( im[ 0 ], im[ 0 ] ), dot( im[ 1 ], im[ 1 ] ), dot( im[ 2 ], im[ 2 ] ) );\n	transformedNormal = im * transformedNormal;\n	#ifdef USE_TANGENT\n		transformedTangent = im * transformedTangent;\n	#endif\n#endif\ntransformedNormal = normalMatrix * transformedNormal;\n#ifdef FLIP_SIDED\n	transformedNormal = - transformedNormal;\n#endif\n#ifdef USE_TANGENT\n	transformedTangent = ( modelViewMatrix * vec4( transformedTangent, 0.0 ) ).xyz;\n	#ifdef FLIP_SIDED\n		transformedTangent = - transformedTangent;\n	#endif\n#endif", displacementmap_pars_vertex: "#ifdef USE_DISPLACEMENTMAP\n	uniform sampler2D displacementMap;\n	uniform float displacementScale;\n	uniform float displacementBias;\n#endif", displacementmap_vertex: "#ifdef USE_DISPLACEMENTMAP\n	transformed += normalize( objectNormal ) * ( texture2D( displacementMap, vDisplacementMapUv ).x * displacementScale + displacementBias );\n#endif", emissivemap_fragment: "#ifdef USE_EMISSIVEMAP\n	vec4 emissiveColor = texture2D( emissiveMap, vEmissiveMapUv );\n	totalEmissiveRadiance *= emissiveColor.rgb;\n#endif", emissivemap_pars_fragment: "#ifdef USE_EMISSIVEMAP\n	uniform sampler2D emissiveMap;\n#endif", colorspace_fragment: "gl_FragColor = linearToOutputTexel( gl_FragColor );", colorspace_pars_fragment: "\nconst mat3 LINEAR_SRGB_TO_LINEAR_DISPLAY_P3 = mat3(\n	vec3( 0.8224621, 0.177538, 0.0 ),\n	vec3( 0.0331941, 0.9668058, 0.0 ),\n	vec3( 0.0170827, 0.0723974, 0.9105199 )\n);\nconst mat3 LINEAR_DISPLAY_P3_TO_LINEAR_SRGB = mat3(\n	vec3( 1.2249401, - 0.2249404, 0.0 ),\n	vec3( - 0.0420569, 1.0420571, 0.0 ),\n	vec3( - 0.0196376, - 0.0786361, 1.0982735 )\n);\nvec4 LinearSRGBToLinearDisplayP3( in vec4 value ) {\n	return vec4( value.rgb * LINEAR_SRGB_TO_LINEAR_DISPLAY_P3, value.a );\n}\nvec4 LinearDisplayP3ToLinearSRGB( in vec4 value ) {\n	return vec4( value.rgb * LINEAR_DISPLAY_P3_TO_LINEAR_SRGB, value.a );\n}\nvec4 LinearTransferOETF( in vec4 value ) {\n	return value;\n}\nvec4 sRGBTransferOETF( in vec4 value ) {\n	return vec4( mix( pow( value.rgb, vec3( 0.41666 ) ) * 1.055 - vec3( 0.055 ), value.rgb * 12.92, vec3( lessThanEqual( value.rgb, vec3( 0.0031308 ) ) ) ), value.a );\n}\nvec4 LinearToLinear( in vec4 value ) {\n	return value;\n}\nvec4 LinearTosRGB( in vec4 value ) {\n	return sRGBTransferOETF( value );\n}", envmap_fragment: "#ifdef USE_ENVMAP\n	#ifdef ENV_WORLDPOS\n		vec3 cameraToFrag;\n		if ( isOrthographic ) {\n			cameraToFrag = normalize( vec3( - viewMatrix[ 0 ][ 2 ], - viewMatrix[ 1 ][ 2 ], - viewMatrix[ 2 ][ 2 ] ) );\n		} else {\n			cameraToFrag = normalize( vWorldPosition - cameraPosition );\n		}\n		vec3 worldNormal = inverseTransformDirection( normal, viewMatrix );\n		#ifdef ENVMAP_MODE_REFLECTION\n			vec3 reflectVec = reflect( cameraToFrag, worldNormal );\n		#else\n			vec3 reflectVec = refract( cameraToFrag, worldNormal, refractionRatio );\n		#endif\n	#else\n		vec3 reflectVec = vReflect;\n	#endif\n	#ifdef ENVMAP_TYPE_CUBE\n		vec4 envColor = textureCube( envMap, vec3( flipEnvMap * reflectVec.x, reflectVec.yz ) );\n	#else\n		vec4 envColor = vec4( 0.0 );\n	#endif\n	#ifdef ENVMAP_BLENDING_MULTIPLY\n		outgoingLight = mix( outgoingLight, outgoingLight * envColor.xyz, specularStrength * reflectivity );\n	#elif defined( ENVMAP_BLENDING_MIX )\n		outgoingLight = mix( outgoingLight, envColor.xyz, specularStrength * reflectivity );\n	#elif defined( ENVMAP_BLENDING_ADD )\n		outgoingLight += envColor.xyz * specularStrength * reflectivity;\n	#endif\n#endif", envmap_common_pars_fragment: "#ifdef USE_ENVMAP\n	uniform float envMapIntensity;\n	uniform float flipEnvMap;\n	#ifdef ENVMAP_TYPE_CUBE\n		uniform samplerCube envMap;\n	#else\n		uniform sampler2D envMap;\n	#endif\n	\n#endif", envmap_pars_fragment: "#ifdef USE_ENVMAP\n	uniform float reflectivity;\n	#if defined( USE_BUMPMAP ) || defined( USE_NORMALMAP ) || defined( PHONG ) || defined( LAMBERT )\n		#define ENV_WORLDPOS\n	#endif\n	#ifdef ENV_WORLDPOS\n		varying vec3 vWorldPosition;\n		uniform float refractionRatio;\n	#else\n		varying vec3 vReflect;\n	#endif\n#endif", envmap_pars_vertex: "#ifdef USE_ENVMAP\n	#if defined( USE_BUMPMAP ) || defined( USE_NORMALMAP ) || defined( PHONG ) || defined( LAMBERT )\n		#define ENV_WORLDPOS\n	#endif\n	#ifdef ENV_WORLDPOS\n		\n		varying vec3 vWorldPosition;\n	#else\n		varying vec3 vReflect;\n		uniform float refractionRatio;\n	#endif\n#endif", envmap_physical_pars_fragment: "#ifdef USE_ENVMAP\n	vec3 getIBLIrradiance( const in vec3 normal ) {\n		#ifdef ENVMAP_TYPE_CUBE_UV\n			vec3 worldNormal = inverseTransformDirection( normal, viewMatrix );\n			vec4 envMapColor = textureCubeUV( envMap, worldNormal, 1.0 );\n			return PI * envMapColor.rgb * envMapIntensity;\n		#else\n			return vec3( 0.0 );\n		#endif\n	}\n	vec3 getIBLRadiance( const in vec3 viewDir, const in vec3 normal, const in float roughness ) {\n		#ifdef ENVMAP_TYPE_CUBE_UV\n			vec3 reflectVec = reflect( - viewDir, normal );\n			reflectVec = normalize( mix( reflectVec, normal, roughness * roughness) );\n			reflectVec = inverseTransformDirection( reflectVec, viewMatrix );\n			vec4 envMapColor = textureCubeUV( envMap, reflectVec, roughness );\n			return envMapColor.rgb * envMapIntensity;\n		#else\n			return vec3( 0.0 );\n		#endif\n	}\n	#ifdef USE_ANISOTROPY\n		vec3 getIBLAnisotropyRadiance( const in vec3 viewDir, const in vec3 normal, const in float roughness, const in vec3 bitangent, const in float anisotropy ) {\n			#ifdef ENVMAP_TYPE_CUBE_UV\n				vec3 bentNormal = cross( bitangent, viewDir );\n				bentNormal = normalize( cross( bentNormal, bitangent ) );\n				bentNormal = normalize( mix( bentNormal, normal, pow2( pow2( 1.0 - anisotropy * ( 1.0 - roughness ) ) ) ) );\n				return getIBLRadiance( viewDir, bentNormal, roughness );\n			#else\n				return vec3( 0.0 );\n			#endif\n		}\n	#endif\n#endif", envmap_vertex: "#ifdef USE_ENVMAP\n	#ifdef ENV_WORLDPOS\n		vWorldPosition = worldPosition.xyz;\n	#else\n		vec3 cameraToVertex;\n		if ( isOrthographic ) {\n			cameraToVertex = normalize( vec3( - viewMatrix[ 0 ][ 2 ], - viewMatrix[ 1 ][ 2 ], - viewMatrix[ 2 ][ 2 ] ) );\n		} else {\n			cameraToVertex = normalize( worldPosition.xyz - cameraPosition );\n		}\n		vec3 worldNormal = inverseTransformDirection( transformedNormal, viewMatrix );\n		#ifdef ENVMAP_MODE_REFLECTION\n			vReflect = reflect( cameraToVertex, worldNormal );\n		#else\n			vReflect = refract( cameraToVertex, worldNormal, refractionRatio );\n		#endif\n	#endif\n#endif", fog_vertex: "#ifdef USE_FOG\n	vFogDepth = - mvPosition.z;\n#endif", fog_pars_vertex: "#ifdef USE_FOG\n	varying float vFogDepth;\n#endif", fog_fragment: "#ifdef USE_FOG\n	#ifdef FOG_EXP2\n		float fogFactor = 1.0 - exp( - fogDensity * fogDensity * vFogDepth * vFogDepth );\n	#else\n		float fogFactor = smoothstep( fogNear, fogFar, vFogDepth );\n	#endif\n	gl_FragColor.rgb = mix( gl_FragColor.rgb, fogColor, fogFactor );\n#endif", fog_pars_fragment: "#ifdef USE_FOG\n	uniform vec3 fogColor;\n	varying float vFogDepth;\n	#ifdef FOG_EXP2\n		uniform float fogDensity;\n	#else\n		uniform float fogNear;\n		uniform float fogFar;\n	#endif\n#endif", gradientmap_pars_fragment: "#ifdef USE_GRADIENTMAP\n	uniform sampler2D gradientMap;\n#endif\nvec3 getGradientIrradiance( vec3 normal, vec3 lightDirection ) {\n	float dotNL = dot( normal, lightDirection );\n	vec2 coord = vec2( dotNL * 0.5 + 0.5, 0.0 );\n	#ifdef USE_GRADIENTMAP\n		return vec3( texture2D( gradientMap, coord ).r );\n	#else\n		vec2 fw = fwidth( coord ) * 0.5;\n		return mix( vec3( 0.7 ), vec3( 1.0 ), smoothstep( 0.7 - fw.x, 0.7 + fw.x, coord.x ) );\n	#endif\n}", lightmap_fragment: "#ifdef USE_LIGHTMAP\n	vec4 lightMapTexel = texture2D( lightMap, vLightMapUv );\n	vec3 lightMapIrradiance = lightMapTexel.rgb * lightMapIntensity;\n	reflectedLight.indirectDiffuse += lightMapIrradiance;\n#endif", lightmap_pars_fragment: "#ifdef USE_LIGHTMAP\n	uniform sampler2D lightMap;\n	uniform float lightMapIntensity;\n#endif", lights_lambert_fragment: "LambertMaterial material;\nmaterial.diffuseColor = diffuseColor.rgb;\nmaterial.specularStrength = specularStrength;", lights_lambert_pars_fragment: "varying vec3 vViewPosition;\nstruct LambertMaterial {\n	vec3 diffuseColor;\n	float specularStrength;\n};\nvoid RE_Direct_Lambert( const in IncidentLight directLight, const in vec3 geometryPosition, const in vec3 geometryNormal, const in vec3 geometryViewDir, const in vec3 geometryClearcoatNormal, const in LambertMaterial material, inout ReflectedLight reflectedLight ) {\n	float dotNL = saturate( dot( geometryNormal, directLight.direction ) );\n	vec3 irradiance = dotNL * directLight.color;\n	reflectedLight.directDiffuse += irradiance * BRDF_Lambert( material.diffuseColor );\n}\nvoid RE_IndirectDiffuse_Lambert( const in vec3 irradiance, const in vec3 geometryPosition, const in vec3 geometryNormal, const in vec3 geometryViewDir, const in vec3 geometryClearcoatNormal, const in LambertMaterial material, inout ReflectedLight reflectedLight ) {\n	reflectedLight.indirectDiffuse += irradiance * BRDF_Lambert( material.diffuseColor );\n}\n#define RE_Direct				RE_Direct_Lambert\n#define RE_IndirectDiffuse		RE_IndirectDiffuse_Lambert", lights_pars_begin: "uniform bool receiveShadow;\nuniform vec3 ambientLightColor;\n#if defined( USE_LIGHT_PROBES )\n	uniform vec3 lightProbe[ 9 ];\n#endif\nvec3 shGetIrradianceAt( in vec3 normal, in vec3 shCoefficients[ 9 ] ) {\n	float x = normal.x, y = normal.y, z = normal.z;\n	vec3 result = shCoefficients[ 0 ] * 0.886227;\n	result += shCoefficients[ 1 ] * 2.0 * 0.511664 * y;\n	result += shCoefficients[ 2 ] * 2.0 * 0.511664 * z;\n	result += shCoefficients[ 3 ] * 2.0 * 0.511664 * x;\n	result += shCoefficients[ 4 ] * 2.0 * 0.429043 * x * y;\n	result += shCoefficients[ 5 ] * 2.0 * 0.429043 * y * z;\n	result += shCoefficients[ 6 ] * ( 0.743125 * z * z - 0.247708 );\n	result += shCoefficients[ 7 ] * 2.0 * 0.429043 * x * z;\n	result += shCoefficients[ 8 ] * 0.429043 * ( x * x - y * y );\n	return result;\n}\nvec3 getLightProbeIrradiance( const in vec3 lightProbe[ 9 ], const in vec3 normal ) {\n	vec3 worldNormal = inverseTransformDirection( normal, viewMatrix );\n	vec3 irradiance = shGetIrradianceAt( worldNormal, lightProbe );\n	return irradiance;\n}\nvec3 getAmbientLightIrradiance( const in vec3 ambientLightColor ) {\n	vec3 irradiance = ambientLightColor;\n	return irradiance;\n}\nfloat getDistanceAttenuation( const in float lightDistance, const in float cutoffDistance, const in float decayExponent ) {\n	#if defined ( LEGACY_LIGHTS )\n		if ( cutoffDistance > 0.0 && decayExponent > 0.0 ) {\n			return pow( saturate( - lightDistance / cutoffDistance + 1.0 ), decayExponent );\n		}\n		return 1.0;\n	#else\n		float distanceFalloff = 1.0 / max( pow( lightDistance, decayExponent ), 0.01 );\n		if ( cutoffDistance > 0.0 ) {\n			distanceFalloff *= pow2( saturate( 1.0 - pow4( lightDistance / cutoffDistance ) ) );\n		}\n		return distanceFalloff;\n	#endif\n}\nfloat getSpotAttenuation( const in float coneCosine, const in float penumbraCosine, const in float angleCosine ) {\n	return smoothstep( coneCosine, penumbraCosine, angleCosine );\n}\n#if NUM_DIR_LIGHTS > 0\n	struct DirectionalLight {\n		vec3 direction;\n		vec3 color;\n	};\n	uniform DirectionalLight directionalLights[ NUM_DIR_LIGHTS ];\n	void getDirectionalLightInfo( const in DirectionalLight directionalLight, out IncidentLight light ) {\n		light.color = directionalLight.color;\n		light.direction = directionalLight.direction;\n		light.visible = true;\n	}\n#endif\n#if NUM_POINT_LIGHTS > 0\n	struct PointLight {\n		vec3 position;\n		vec3 color;\n		float distance;\n		float decay;\n	};\n	uniform PointLight pointLights[ NUM_POINT_LIGHTS ];\n	void getPointLightInfo( const in PointLight pointLight, const in vec3 geometryPosition, out IncidentLight light ) {\n		vec3 lVector = pointLight.position - geometryPosition;\n		light.direction = normalize( lVector );\n		float lightDistance = length( lVector );\n		light.color = pointLight.color;\n		light.color *= getDistanceAttenuation( lightDistance, pointLight.distance, pointLight.decay );\n		light.visible = ( light.color != vec3( 0.0 ) );\n	}\n#endif\n#if NUM_SPOT_LIGHTS > 0\n	struct SpotLight {\n		vec3 position;\n		vec3 direction;\n		vec3 color;\n		float distance;\n		float decay;\n		float coneCos;\n		float penumbraCos;\n	};\n	uniform SpotLight spotLights[ NUM_SPOT_LIGHTS ];\n	void getSpotLightInfo( const in SpotLight spotLight, const in vec3 geometryPosition, out IncidentLight light ) {\n		vec3 lVector = spotLight.position - geometryPosition;\n		light.direction = normalize( lVector );\n		float angleCos = dot( light.direction, spotLight.direction );\n		float spotAttenuation = getSpotAttenuation( spotLight.coneCos, spotLight.penumbraCos, angleCos );\n		if ( spotAttenuation > 0.0 ) {\n			float lightDistance = length( lVector );\n			light.color = spotLight.color * spotAttenuation;\n			light.color *= getDistanceAttenuation( lightDistance, spotLight.distance, spotLight.decay );\n			light.visible = ( light.color != vec3( 0.0 ) );\n		} else {\n			light.color = vec3( 0.0 );\n			light.visible = false;\n		}\n	}\n#endif\n#if NUM_RECT_AREA_LIGHTS > 0\n	struct RectAreaLight {\n		vec3 color;\n		vec3 position;\n		vec3 halfWidth;\n		vec3 halfHeight;\n	};\n	uniform sampler2D ltc_1;	uniform sampler2D ltc_2;\n	uniform RectAreaLight rectAreaLights[ NUM_RECT_AREA_LIGHTS ];\n#endif\n#if NUM_HEMI_LIGHTS > 0\n	struct HemisphereLight {\n		vec3 direction;\n		vec3 skyColor;\n		vec3 groundColor;\n	};\n	uniform HemisphereLight hemisphereLights[ NUM_HEMI_LIGHTS ];\n	vec3 getHemisphereLightIrradiance( const in HemisphereLight hemiLight, const in vec3 normal ) {\n		float dotNL = dot( normal, hemiLight.direction );\n		float hemiDiffuseWeight = 0.5 * dotNL + 0.5;\n		vec3 irradiance = mix( hemiLight.groundColor, hemiLight.skyColor, hemiDiffuseWeight );\n		return irradiance;\n	}\n#endif", lights_toon_fragment: "ToonMaterial material;\nmaterial.diffuseColor = diffuseColor.rgb;", lights_toon_pars_fragment: "varying vec3 vViewPosition;\nstruct ToonMaterial {\n	vec3 diffuseColor;\n};\nvoid RE_Direct_Toon( const in IncidentLight directLight, const in vec3 geometryPosition, const in vec3 geometryNormal, const in vec3 geometryViewDir, const in vec3 geometryClearcoatNormal, const in ToonMaterial material, inout ReflectedLight reflectedLight ) {\n	vec3 irradiance = getGradientIrradiance( geometryNormal, directLight.direction ) * directLight.color;\n	reflectedLight.directDiffuse += irradiance * BRDF_Lambert( material.diffuseColor );\n}\nvoid RE_IndirectDiffuse_Toon( const in vec3 irradiance, const in vec3 geometryPosition, const in vec3 geometryNormal, const in vec3 geometryViewDir, const in vec3 geometryClearcoatNormal, const in ToonMaterial material, inout ReflectedLight reflectedLight ) {\n	reflectedLight.indirectDiffuse += irradiance * BRDF_Lambert( material.diffuseColor );\n}\n#define RE_Direct				RE_Direct_Toon\n#define RE_IndirectDiffuse		RE_IndirectDiffuse_Toon", lights_phong_fragment: "BlinnPhongMaterial material;\nmaterial.diffuseColor = diffuseColor.rgb;\nmaterial.specularColor = specular;\nmaterial.specularShininess = shininess;\nmaterial.specularStrength = specularStrength;", lights_phong_pars_fragment: "varying vec3 vViewPosition;\nstruct BlinnPhongMaterial {\n	vec3 diffuseColor;\n	vec3 specularColor;\n	float specularShininess;\n	float specularStrength;\n};\nvoid RE_Direct_BlinnPhong( const in IncidentLight directLight, const in vec3 geometryPosition, const in vec3 geometryNormal, const in vec3 geometryViewDir, const in vec3 geometryClearcoatNormal, const in BlinnPhongMaterial material, inout ReflectedLight reflectedLight ) {\n	float dotNL = saturate( dot( geometryNormal, directLight.direction ) );\n	vec3 irradiance = dotNL * directLight.color;\n	reflectedLight.directDiffuse += irradiance * BRDF_Lambert( material.diffuseColor );\n	reflectedLight.directSpecular += irradiance * BRDF_BlinnPhong( directLight.direction, geometryViewDir, geometryNormal, material.specularColor, material.specularShininess ) * material.specularStrength;\n}\nvoid RE_IndirectDiffuse_BlinnPhong( const in vec3 irradiance, const in vec3 geometryPosition, const in vec3 geometryNormal, const in vec3 geometryViewDir, const in vec3 geometryClearcoatNormal, const in BlinnPhongMaterial material, inout ReflectedLight reflectedLight ) {\n	reflectedLight.indirectDiffuse += irradiance * BRDF_Lambert( material.diffuseColor );\n}\n#define RE_Direct				RE_Direct_BlinnPhong\n#define RE_IndirectDiffuse		RE_IndirectDiffuse_BlinnPhong", lights_physical_fragment: "PhysicalMaterial material;\nmaterial.diffuseColor = diffuseColor.rgb * ( 1.0 - metalnessFactor );\nvec3 dxy = max( abs( dFdx( nonPerturbedNormal ) ), abs( dFdy( nonPerturbedNormal ) ) );\nfloat geometryRoughness = max( max( dxy.x, dxy.y ), dxy.z );\nmaterial.roughness = max( roughnessFactor, 0.0525 );material.roughness += geometryRoughness;\nmaterial.roughness = min( material.roughness, 1.0 );\n#ifdef IOR\n	material.ior = ior;\n	#ifdef USE_SPECULAR\n		float specularIntensityFactor = specularIntensity;\n		vec3 specularColorFactor = specularColor;\n		#ifdef USE_SPECULAR_COLORMAP\n			specularColorFactor *= texture2D( specularColorMap, vSpecularColorMapUv ).rgb;\n		#endif\n		#ifdef USE_SPECULAR_INTENSITYMAP\n			specularIntensityFactor *= texture2D( specularIntensityMap, vSpecularIntensityMapUv ).a;\n		#endif\n		material.specularF90 = mix( specularIntensityFactor, 1.0, metalnessFactor );\n	#else\n		float specularIntensityFactor = 1.0;\n		vec3 specularColorFactor = vec3( 1.0 );\n		material.specularF90 = 1.0;\n	#endif\n	material.specularColor = mix( min( pow2( ( material.ior - 1.0 ) / ( material.ior + 1.0 ) ) * specularColorFactor, vec3( 1.0 ) ) * specularIntensityFactor, diffuseColor.rgb, metalnessFactor );\n#else\n	material.specularColor = mix( vec3( 0.04 ), diffuseColor.rgb, metalnessFactor );\n	material.specularF90 = 1.0;\n#endif\n#ifdef USE_CLEARCOAT\n	material.clearcoat = clearcoat;\n	material.clearcoatRoughness = clearcoatRoughness;\n	material.clearcoatF0 = vec3( 0.04 );\n	material.clearcoatF90 = 1.0;\n	#ifdef USE_CLEARCOATMAP\n		material.clearcoat *= texture2D( clearcoatMap, vClearcoatMapUv ).x;\n	#endif\n	#ifdef USE_CLEARCOAT_ROUGHNESSMAP\n		material.clearcoatRoughness *= texture2D( clearcoatRoughnessMap, vClearcoatRoughnessMapUv ).y;\n	#endif\n	material.clearcoat = saturate( material.clearcoat );	material.clearcoatRoughness = max( material.clearcoatRoughness, 0.0525 );\n	material.clearcoatRoughness += geometryRoughness;\n	material.clearcoatRoughness = min( material.clearcoatRoughness, 1.0 );\n#endif\n#ifdef USE_IRIDESCENCE\n	material.iridescence = iridescence;\n	material.iridescenceIOR = iridescenceIOR;\n	#ifdef USE_IRIDESCENCEMAP\n		material.iridescence *= texture2D( iridescenceMap, vIridescenceMapUv ).r;\n	#endif\n	#ifdef USE_IRIDESCENCE_THICKNESSMAP\n		material.iridescenceThickness = (iridescenceThicknessMaximum - iridescenceThicknessMinimum) * texture2D( iridescenceThicknessMap, vIridescenceThicknessMapUv ).g + iridescenceThicknessMinimum;\n	#else\n		material.iridescenceThickness = iridescenceThicknessMaximum;\n	#endif\n#endif\n#ifdef USE_SHEEN\n	material.sheenColor = sheenColor;\n	#ifdef USE_SHEEN_COLORMAP\n		material.sheenColor *= texture2D( sheenColorMap, vSheenColorMapUv ).rgb;\n	#endif\n	material.sheenRoughness = clamp( sheenRoughness, 0.07, 1.0 );\n	#ifdef USE_SHEEN_ROUGHNESSMAP\n		material.sheenRoughness *= texture2D( sheenRoughnessMap, vSheenRoughnessMapUv ).a;\n	#endif\n#endif\n#ifdef USE_ANISOTROPY\n	#ifdef USE_ANISOTROPYMAP\n		mat2 anisotropyMat = mat2( anisotropyVector.x, anisotropyVector.y, - anisotropyVector.y, anisotropyVector.x );\n		vec3 anisotropyPolar = texture2D( anisotropyMap, vAnisotropyMapUv ).rgb;\n		vec2 anisotropyV = anisotropyMat * normalize( 2.0 * anisotropyPolar.rg - vec2( 1.0 ) ) * anisotropyPolar.b;\n	#else\n		vec2 anisotropyV = anisotropyVector;\n	#endif\n	material.anisotropy = length( anisotropyV );\n	if( material.anisotropy == 0.0 ) {\n		anisotropyV = vec2( 1.0, 0.0 );\n	} else {\n		anisotropyV /= material.anisotropy;\n		material.anisotropy = saturate( material.anisotropy );\n	}\n	material.alphaT = mix( pow2( material.roughness ), 1.0, pow2( material.anisotropy ) );\n	material.anisotropyT = tbn[ 0 ] * anisotropyV.x + tbn[ 1 ] * anisotropyV.y;\n	material.anisotropyB = tbn[ 1 ] * anisotropyV.x - tbn[ 0 ] * anisotropyV.y;\n#endif", lights_physical_pars_fragment: "struct PhysicalMaterial {\n	vec3 diffuseColor;\n	float roughness;\n	vec3 specularColor;\n	float specularF90;\n	#ifdef USE_CLEARCOAT\n		float clearcoat;\n		float clearcoatRoughness;\n		vec3 clearcoatF0;\n		float clearcoatF90;\n	#endif\n	#ifdef USE_IRIDESCENCE\n		float iridescence;\n		float iridescenceIOR;\n		float iridescenceThickness;\n		vec3 iridescenceFresnel;\n		vec3 iridescenceF0;\n	#endif\n	#ifdef USE_SHEEN\n		vec3 sheenColor;\n		float sheenRoughness;\n	#endif\n	#ifdef IOR\n		float ior;\n	#endif\n	#ifdef USE_TRANSMISSION\n		float transmission;\n		float transmissionAlpha;\n		float thickness;\n		float attenuationDistance;\n		vec3 attenuationColor;\n	#endif\n	#ifdef USE_ANISOTROPY\n		float anisotropy;\n		float alphaT;\n		vec3 anisotropyT;\n		vec3 anisotropyB;\n	#endif\n};\nvec3 clearcoatSpecularDirect = vec3( 0.0 );\nvec3 clearcoatSpecularIndirect = vec3( 0.0 );\nvec3 sheenSpecularDirect = vec3( 0.0 );\nvec3 sheenSpecularIndirect = vec3(0.0 );\nvec3 Schlick_to_F0( const in vec3 f, const in float f90, const in float dotVH ) {\n    float x = clamp( 1.0 - dotVH, 0.0, 1.0 );\n    float x2 = x * x;\n    float x5 = clamp( x * x2 * x2, 0.0, 0.9999 );\n    return ( f - vec3( f90 ) * x5 ) / ( 1.0 - x5 );\n}\nfloat V_GGX_SmithCorrelated( const in float alpha, const in float dotNL, const in float dotNV ) {\n	float a2 = pow2( alpha );\n	float gv = dotNL * sqrt( a2 + ( 1.0 - a2 ) * pow2( dotNV ) );\n	float gl = dotNV * sqrt( a2 + ( 1.0 - a2 ) * pow2( dotNL ) );\n	return 0.5 / max( gv + gl, EPSILON );\n}\nfloat D_GGX( const in float alpha, const in float dotNH ) {\n	float a2 = pow2( alpha );\n	float denom = pow2( dotNH ) * ( a2 - 1.0 ) + 1.0;\n	return RECIPROCAL_PI * a2 / pow2( denom );\n}\n#ifdef USE_ANISOTROPY\n	float V_GGX_SmithCorrelated_Anisotropic( const in float alphaT, const in float alphaB, const in float dotTV, const in float dotBV, const in float dotTL, const in float dotBL, const in float dotNV, const in float dotNL ) {\n		float gv = dotNL * length( vec3( alphaT * dotTV, alphaB * dotBV, dotNV ) );\n		float gl = dotNV * length( vec3( alphaT * dotTL, alphaB * dotBL, dotNL ) );\n		float v = 0.5 / ( gv + gl );\n		return saturate(v);\n	}\n	float D_GGX_Anisotropic( const in float alphaT, const in float alphaB, const in float dotNH, const in float dotTH, const in float dotBH ) {\n		float a2 = alphaT * alphaB;\n		highp vec3 v = vec3( alphaB * dotTH, alphaT * dotBH, a2 * dotNH );\n		highp float v2 = dot( v, v );\n		float w2 = a2 / v2;\n		return RECIPROCAL_PI * a2 * pow2 ( w2 );\n	}\n#endif\n#ifdef USE_CLEARCOAT\n	vec3 BRDF_GGX_Clearcoat( const in vec3 lightDir, const in vec3 viewDir, const in vec3 normal, const in PhysicalMaterial material) {\n		vec3 f0 = material.clearcoatF0;\n		float f90 = material.clearcoatF90;\n		float roughness = material.clearcoatRoughness;\n		float alpha = pow2( roughness );\n		vec3 halfDir = normalize( lightDir + viewDir );\n		float dotNL = saturate( dot( normal, lightDir ) );\n		float dotNV = saturate( dot( normal, viewDir ) );\n		float dotNH = saturate( dot( normal, halfDir ) );\n		float dotVH = saturate( dot( viewDir, halfDir ) );\n		vec3 F = F_Schlick( f0, f90, dotVH );\n		float V = V_GGX_SmithCorrelated( alpha, dotNL, dotNV );\n		float D = D_GGX( alpha, dotNH );\n		return F * ( V * D );\n	}\n#endif\nvec3 BRDF_GGX( const in vec3 lightDir, const in vec3 viewDir, const in vec3 normal, const in PhysicalMaterial material ) {\n	vec3 f0 = material.specularColor;\n	float f90 = material.specularF90;\n	float roughness = material.roughness;\n	float alpha = pow2( roughness );\n	vec3 halfDir = normalize( lightDir + viewDir );\n	float dotNL = saturate( dot( normal, lightDir ) );\n	float dotNV = saturate( dot( normal, viewDir ) );\n	float dotNH = saturate( dot( normal, halfDir ) );\n	float dotVH = saturate( dot( viewDir, halfDir ) );\n	vec3 F = F_Schlick( f0, f90, dotVH );\n	#ifdef USE_IRIDESCENCE\n		F = mix( F, material.iridescenceFresnel, material.iridescence );\n	#endif\n	#ifdef USE_ANISOTROPY\n		float dotTL = dot( material.anisotropyT, lightDir );\n		float dotTV = dot( material.anisotropyT, viewDir );\n		float dotTH = dot( material.anisotropyT, halfDir );\n		float dotBL = dot( material.anisotropyB, lightDir );\n		float dotBV = dot( material.anisotropyB, viewDir );\n		float dotBH = dot( material.anisotropyB, halfDir );\n		float V = V_GGX_SmithCorrelated_Anisotropic( material.alphaT, alpha, dotTV, dotBV, dotTL, dotBL, dotNV, dotNL );\n		float D = D_GGX_Anisotropic( material.alphaT, alpha, dotNH, dotTH, dotBH );\n	#else\n		float V = V_GGX_SmithCorrelated( alpha, dotNL, dotNV );\n		float D = D_GGX( alpha, dotNH );\n	#endif\n	return F * ( V * D );\n}\nvec2 LTC_Uv( const in vec3 N, const in vec3 V, const in float roughness ) {\n	const float LUT_SIZE = 64.0;\n	const float LUT_SCALE = ( LUT_SIZE - 1.0 ) / LUT_SIZE;\n	const float LUT_BIAS = 0.5 / LUT_SIZE;\n	float dotNV = saturate( dot( N, V ) );\n	vec2 uv = vec2( roughness, sqrt( 1.0 - dotNV ) );\n	uv = uv * LUT_SCALE + LUT_BIAS;\n	return uv;\n}\nfloat LTC_ClippedSphereFormFactor( const in vec3 f ) {\n	float l = length( f );\n	return max( ( l * l + f.z ) / ( l + 1.0 ), 0.0 );\n}\nvec3 LTC_EdgeVectorFormFactor( const in vec3 v1, const in vec3 v2 ) {\n	float x = dot( v1, v2 );\n	float y = abs( x );\n	float a = 0.8543985 + ( 0.4965155 + 0.0145206 * y ) * y;\n	float b = 3.4175940 + ( 4.1616724 + y ) * y;\n	float v = a / b;\n	float theta_sintheta = ( x > 0.0 ) ? v : 0.5 * inversesqrt( max( 1.0 - x * x, 1e-7 ) ) - v;\n	return cross( v1, v2 ) * theta_sintheta;\n}\nvec3 LTC_Evaluate( const in vec3 N, const in vec3 V, const in vec3 P, const in mat3 mInv, const in vec3 rectCoords[ 4 ] ) {\n	vec3 v1 = rectCoords[ 1 ] - rectCoords[ 0 ];\n	vec3 v2 = rectCoords[ 3 ] - rectCoords[ 0 ];\n	vec3 lightNormal = cross( v1, v2 );\n	if( dot( lightNormal, P - rectCoords[ 0 ] ) < 0.0 ) return vec3( 0.0 );\n	vec3 T1, T2;\n	T1 = normalize( V - N * dot( V, N ) );\n	T2 = - cross( N, T1 );\n	mat3 mat = mInv * transposeMat3( mat3( T1, T2, N ) );\n	vec3 coords[ 4 ];\n	coords[ 0 ] = mat * ( rectCoords[ 0 ] - P );\n	coords[ 1 ] = mat * ( rectCoords[ 1 ] - P );\n	coords[ 2 ] = mat * ( rectCoords[ 2 ] - P );\n	coords[ 3 ] = mat * ( rectCoords[ 3 ] - P );\n	coords[ 0 ] = normalize( coords[ 0 ] );\n	coords[ 1 ] = normalize( coords[ 1 ] );\n	coords[ 2 ] = normalize( coords[ 2 ] );\n	coords[ 3 ] = normalize( coords[ 3 ] );\n	vec3 vectorFormFactor = vec3( 0.0 );\n	vectorFormFactor += LTC_EdgeVectorFormFactor( coords[ 0 ], coords[ 1 ] );\n	vectorFormFactor += LTC_EdgeVectorFormFactor( coords[ 1 ], coords[ 2 ] );\n	vectorFormFactor += LTC_EdgeVectorFormFactor( coords[ 2 ], coords[ 3 ] );\n	vectorFormFactor += LTC_EdgeVectorFormFactor( coords[ 3 ], coords[ 0 ] );\n	float result = LTC_ClippedSphereFormFactor( vectorFormFactor );\n	return vec3( result );\n}\n#if defined( USE_SHEEN )\nfloat D_Charlie( float roughness, float dotNH ) {\n	float alpha = pow2( roughness );\n	float invAlpha = 1.0 / alpha;\n	float cos2h = dotNH * dotNH;\n	float sin2h = max( 1.0 - cos2h, 0.0078125 );\n	return ( 2.0 + invAlpha ) * pow( sin2h, invAlpha * 0.5 ) / ( 2.0 * PI );\n}\nfloat V_Neubelt( float dotNV, float dotNL ) {\n	return saturate( 1.0 / ( 4.0 * ( dotNL + dotNV - dotNL * dotNV ) ) );\n}\nvec3 BRDF_Sheen( const in vec3 lightDir, const in vec3 viewDir, const in vec3 normal, vec3 sheenColor, const in float sheenRoughness ) {\n	vec3 halfDir = normalize( lightDir + viewDir );\n	float dotNL = saturate( dot( normal, lightDir ) );\n	float dotNV = saturate( dot( normal, viewDir ) );\n	float dotNH = saturate( dot( normal, halfDir ) );\n	float D = D_Charlie( sheenRoughness, dotNH );\n	float V = V_Neubelt( dotNV, dotNL );\n	return sheenColor * ( D * V );\n}\n#endif\nfloat IBLSheenBRDF( const in vec3 normal, const in vec3 viewDir, const in float roughness ) {\n	float dotNV = saturate( dot( normal, viewDir ) );\n	float r2 = roughness * roughness;\n	float a = roughness < 0.25 ? -339.2 * r2 + 161.4 * roughness - 25.9 : -8.48 * r2 + 14.3 * roughness - 9.95;\n	float b = roughness < 0.25 ? 44.0 * r2 - 23.7 * roughness + 3.26 : 1.97 * r2 - 3.27 * roughness + 0.72;\n	float DG = exp( a * dotNV + b ) + ( roughness < 0.25 ? 0.0 : 0.1 * ( roughness - 0.25 ) );\n	return saturate( DG * RECIPROCAL_PI );\n}\nvec2 DFGApprox( const in vec3 normal, const in vec3 viewDir, const in float roughness ) {\n	float dotNV = saturate( dot( normal, viewDir ) );\n	const vec4 c0 = vec4( - 1, - 0.0275, - 0.572, 0.022 );\n	const vec4 c1 = vec4( 1, 0.0425, 1.04, - 0.04 );\n	vec4 r = roughness * c0 + c1;\n	float a004 = min( r.x * r.x, exp2( - 9.28 * dotNV ) ) * r.x + r.y;\n	vec2 fab = vec2( - 1.04, 1.04 ) * a004 + r.zw;\n	return fab;\n}\nvec3 EnvironmentBRDF( const in vec3 normal, const in vec3 viewDir, const in vec3 specularColor, const in float specularF90, const in float roughness ) {\n	vec2 fab = DFGApprox( normal, viewDir, roughness );\n	return specularColor * fab.x + specularF90 * fab.y;\n}\n#ifdef USE_IRIDESCENCE\nvoid computeMultiscatteringIridescence( const in vec3 normal, const in vec3 viewDir, const in vec3 specularColor, const in float specularF90, const in float iridescence, const in vec3 iridescenceF0, const in float roughness, inout vec3 singleScatter, inout vec3 multiScatter ) {\n#else\nvoid computeMultiscattering( const in vec3 normal, const in vec3 viewDir, const in vec3 specularColor, const in float specularF90, const in float roughness, inout vec3 singleScatter, inout vec3 multiScatter ) {\n#endif\n	vec2 fab = DFGApprox( normal, viewDir, roughness );\n	#ifdef USE_IRIDESCENCE\n		vec3 Fr = mix( specularColor, iridescenceF0, iridescence );\n	#else\n		vec3 Fr = specularColor;\n	#endif\n	vec3 FssEss = Fr * fab.x + specularF90 * fab.y;\n	float Ess = fab.x + fab.y;\n	float Ems = 1.0 - Ess;\n	vec3 Favg = Fr + ( 1.0 - Fr ) * 0.047619;	vec3 Fms = FssEss * Favg / ( 1.0 - Ems * Favg );\n	singleScatter += FssEss;\n	multiScatter += Fms * Ems;\n}\n#if NUM_RECT_AREA_LIGHTS > 0\n	void RE_Direct_RectArea_Physical( const in RectAreaLight rectAreaLight, const in vec3 geometryPosition, const in vec3 geometryNormal, const in vec3 geometryViewDir, const in vec3 geometryClearcoatNormal, const in PhysicalMaterial material, inout ReflectedLight reflectedLight ) {\n		vec3 normal = geometryNormal;\n		vec3 viewDir = geometryViewDir;\n		vec3 position = geometryPosition;\n		vec3 lightPos = rectAreaLight.position;\n		vec3 halfWidth = rectAreaLight.halfWidth;\n		vec3 halfHeight = rectAreaLight.halfHeight;\n		vec3 lightColor = rectAreaLight.color;\n		float roughness = material.roughness;\n		vec3 rectCoords[ 4 ];\n		rectCoords[ 0 ] = lightPos + halfWidth - halfHeight;		rectCoords[ 1 ] = lightPos - halfWidth - halfHeight;\n		rectCoords[ 2 ] = lightPos - halfWidth + halfHeight;\n		rectCoords[ 3 ] = lightPos + halfWidth + halfHeight;\n		vec2 uv = LTC_Uv( normal, viewDir, roughness );\n		vec4 t1 = texture2D( ltc_1, uv );\n		vec4 t2 = texture2D( ltc_2, uv );\n		mat3 mInv = mat3(\n			vec3( t1.x, 0, t1.y ),\n			vec3(    0, 1,    0 ),\n			vec3( t1.z, 0, t1.w )\n		);\n		vec3 fresnel = ( material.specularColor * t2.x + ( vec3( 1.0 ) - material.specularColor ) * t2.y );\n		reflectedLight.directSpecular += lightColor * fresnel * LTC_Evaluate( normal, viewDir, position, mInv, rectCoords );\n		reflectedLight.directDiffuse += lightColor * material.diffuseColor * LTC_Evaluate( normal, viewDir, position, mat3( 1.0 ), rectCoords );\n	}\n#endif\nvoid RE_Direct_Physical( const in IncidentLight directLight, const in vec3 geometryPosition, const in vec3 geometryNormal, const in vec3 geometryViewDir, const in vec3 geometryClearcoatNormal, const in PhysicalMaterial material, inout ReflectedLight reflectedLight ) {\n	float dotNL = saturate( dot( geometryNormal, directLight.direction ) );\n	vec3 irradiance = dotNL * directLight.color;\n	#ifdef USE_CLEARCOAT\n		float dotNLcc = saturate( dot( geometryClearcoatNormal, directLight.direction ) );\n		vec3 ccIrradiance = dotNLcc * directLight.color;\n		clearcoatSpecularDirect += ccIrradiance * BRDF_GGX_Clearcoat( directLight.direction, geometryViewDir, geometryClearcoatNormal, material );\n	#endif\n	#ifdef USE_SHEEN\n		sheenSpecularDirect += irradiance * BRDF_Sheen( directLight.direction, geometryViewDir, geometryNormal, material.sheenColor, material.sheenRoughness );\n	#endif\n	reflectedLight.directSpecular += irradiance * BRDF_GGX( directLight.direction, geometryViewDir, geometryNormal, material );\n	reflectedLight.directDiffuse += irradiance * BRDF_Lambert( material.diffuseColor );\n}\nvoid RE_IndirectDiffuse_Physical( const in vec3 irradiance, const in vec3 geometryPosition, const in vec3 geometryNormal, const in vec3 geometryViewDir, const in vec3 geometryClearcoatNormal, const in PhysicalMaterial material, inout ReflectedLight reflectedLight ) {\n	reflectedLight.indirectDiffuse += irradiance * BRDF_Lambert( material.diffuseColor );\n}\nvoid RE_IndirectSpecular_Physical( const in vec3 radiance, const in vec3 irradiance, const in vec3 clearcoatRadiance, const in vec3 geometryPosition, const in vec3 geometryNormal, const in vec3 geometryViewDir, const in vec3 geometryClearcoatNormal, const in PhysicalMaterial material, inout ReflectedLight reflectedLight) {\n	#ifdef USE_CLEARCOAT\n		clearcoatSpecularIndirect += clearcoatRadiance * EnvironmentBRDF( geometryClearcoatNormal, geometryViewDir, material.clearcoatF0, material.clearcoatF90, material.clearcoatRoughness );\n	#endif\n	#ifdef USE_SHEEN\n		sheenSpecularIndirect += irradiance * material.sheenColor * IBLSheenBRDF( geometryNormal, geometryViewDir, material.sheenRoughness );\n	#endif\n	vec3 singleScattering = vec3( 0.0 );\n	vec3 multiScattering = vec3( 0.0 );\n	vec3 cosineWeightedIrradiance = irradiance * RECIPROCAL_PI;\n	#ifdef USE_IRIDESCENCE\n		computeMultiscatteringIridescence( geometryNormal, geometryViewDir, material.specularColor, material.specularF90, material.iridescence, material.iridescenceFresnel, material.roughness, singleScattering, multiScattering );\n	#else\n		computeMultiscattering( geometryNormal, geometryViewDir, material.specularColor, material.specularF90, material.roughness, singleScattering, multiScattering );\n	#endif\n	vec3 totalScattering = singleScattering + multiScattering;\n	vec3 diffuse = material.diffuseColor * ( 1.0 - max( max( totalScattering.r, totalScattering.g ), totalScattering.b ) );\n	reflectedLight.indirectSpecular += radiance * singleScattering;\n	reflectedLight.indirectSpecular += multiScattering * cosineWeightedIrradiance;\n	reflectedLight.indirectDiffuse += diffuse * cosineWeightedIrradiance;\n}\n#define RE_Direct				RE_Direct_Physical\n#define RE_Direct_RectArea		RE_Direct_RectArea_Physical\n#define RE_IndirectDiffuse		RE_IndirectDiffuse_Physical\n#define RE_IndirectSpecular		RE_IndirectSpecular_Physical\nfloat computeSpecularOcclusion( const in float dotNV, const in float ambientOcclusion, const in float roughness ) {\n	return saturate( pow( dotNV + ambientOcclusion, exp2( - 16.0 * roughness - 1.0 ) ) - 1.0 + ambientOcclusion );\n}", lights_fragment_begin: "\nvec3 geometryPosition = - vViewPosition;\nvec3 geometryNormal = normal;\nvec3 geometryViewDir = ( isOrthographic ) ? vec3( 0, 0, 1 ) : normalize( vViewPosition );\nvec3 geometryClearcoatNormal = vec3( 0.0 );\n#ifdef USE_CLEARCOAT\n	geometryClearcoatNormal = clearcoatNormal;\n#endif\n#ifdef USE_IRIDESCENCE\n	float dotNVi = saturate( dot( normal, geometryViewDir ) );\n	if ( material.iridescenceThickness == 0.0 ) {\n		material.iridescence = 0.0;\n	} else {\n		material.iridescence = saturate( material.iridescence );\n	}\n	if ( material.iridescence > 0.0 ) {\n		material.iridescenceFresnel = evalIridescence( 1.0, material.iridescenceIOR, dotNVi, material.iridescenceThickness, material.specularColor );\n		material.iridescenceF0 = Schlick_to_F0( material.iridescenceFresnel, 1.0, dotNVi );\n	}\n#endif\nIncidentLight directLight;\n#if ( NUM_POINT_LIGHTS > 0 ) && defined( RE_Direct )\n	PointLight pointLight;\n	#if defined( USE_SHADOWMAP ) && NUM_POINT_LIGHT_SHADOWS > 0\n	PointLightShadow pointLightShadow;\n	#endif\n	#pragma unroll_loop_start\n	for ( int i = 0; i < NUM_POINT_LIGHTS; i ++ ) {\n		pointLight = pointLights[ i ];\n		getPointLightInfo( pointLight, geometryPosition, directLight );\n		#if defined( USE_SHADOWMAP ) && ( UNROLLED_LOOP_INDEX < NUM_POINT_LIGHT_SHADOWS )\n		pointLightShadow = pointLightShadows[ i ];\n		directLight.color *= ( directLight.visible && receiveShadow ) ? getPointShadow( pointShadowMap[ i ], pointLightShadow.shadowMapSize, pointLightShadow.shadowBias, pointLightShadow.shadowRadius, vPointShadowCoord[ i ], pointLightShadow.shadowCameraNear, pointLightShadow.shadowCameraFar ) : 1.0;\n		#endif\n		RE_Direct( directLight, geometryPosition, geometryNormal, geometryViewDir, geometryClearcoatNormal, material, reflectedLight );\n	}\n	#pragma unroll_loop_end\n#endif\n#if ( NUM_SPOT_LIGHTS > 0 ) && defined( RE_Direct )\n	SpotLight spotLight;\n	vec4 spotColor;\n	vec3 spotLightCoord;\n	bool inSpotLightMap;\n	#if defined( USE_SHADOWMAP ) && NUM_SPOT_LIGHT_SHADOWS > 0\n	SpotLightShadow spotLightShadow;\n	#endif\n	#pragma unroll_loop_start\n	for ( int i = 0; i < NUM_SPOT_LIGHTS; i ++ ) {\n		spotLight = spotLights[ i ];\n		getSpotLightInfo( spotLight, geometryPosition, directLight );\n		#if ( UNROLLED_LOOP_INDEX < NUM_SPOT_LIGHT_SHADOWS_WITH_MAPS )\n		#define SPOT_LIGHT_MAP_INDEX UNROLLED_LOOP_INDEX\n		#elif ( UNROLLED_LOOP_INDEX < NUM_SPOT_LIGHT_SHADOWS )\n		#define SPOT_LIGHT_MAP_INDEX NUM_SPOT_LIGHT_MAPS\n		#else\n		#define SPOT_LIGHT_MAP_INDEX ( UNROLLED_LOOP_INDEX - NUM_SPOT_LIGHT_SHADOWS + NUM_SPOT_LIGHT_SHADOWS_WITH_MAPS )\n		#endif\n		#if ( SPOT_LIGHT_MAP_INDEX < NUM_SPOT_LIGHT_MAPS )\n			spotLightCoord = vSpotLightCoord[ i ].xyz / vSpotLightCoord[ i ].w;\n			inSpotLightMap = all( lessThan( abs( spotLightCoord * 2. - 1. ), vec3( 1.0 ) ) );\n			spotColor = texture2D( spotLightMap[ SPOT_LIGHT_MAP_INDEX ], spotLightCoord.xy );\n			directLight.color = inSpotLightMap ? directLight.color * spotColor.rgb : directLight.color;\n		#endif\n		#undef SPOT_LIGHT_MAP_INDEX\n		#if defined( USE_SHADOWMAP ) && ( UNROLLED_LOOP_INDEX < NUM_SPOT_LIGHT_SHADOWS )\n		spotLightShadow = spotLightShadows[ i ];\n		directLight.color *= ( directLight.visible && receiveShadow ) ? getShadow( spotShadowMap[ i ], spotLightShadow.shadowMapSize, spotLightShadow.shadowBias, spotLightShadow.shadowRadius, vSpotLightCoord[ i ] ) : 1.0;\n		#endif\n		RE_Direct( directLight, geometryPosition, geometryNormal, geometryViewDir, geometryClearcoatNormal, material, reflectedLight );\n	}\n	#pragma unroll_loop_end\n#endif\n#if ( NUM_DIR_LIGHTS > 0 ) && defined( RE_Direct )\n	DirectionalLight directionalLight;\n	#if defined( USE_SHADOWMAP ) && NUM_DIR_LIGHT_SHADOWS > 0\n	DirectionalLightShadow directionalLightShadow;\n	#endif\n	#pragma unroll_loop_start\n	for ( int i = 0; i < NUM_DIR_LIGHTS; i ++ ) {\n		directionalLight = directionalLights[ i ];\n		getDirectionalLightInfo( directionalLight, directLight );\n		#if defined( USE_SHADOWMAP ) && ( UNROLLED_LOOP_INDEX < NUM_DIR_LIGHT_SHADOWS )\n		directionalLightShadow = directionalLightShadows[ i ];\n		directLight.color *= ( directLight.visible && receiveShadow ) ? getShadow( directionalShadowMap[ i ], directionalLightShadow.shadowMapSize, directionalLightShadow.shadowBias, directionalLightShadow.shadowRadius, vDirectionalShadowCoord[ i ] ) : 1.0;\n		#endif\n		RE_Direct( directLight, geometryPosition, geometryNormal, geometryViewDir, geometryClearcoatNormal, material, reflectedLight );\n	}\n	#pragma unroll_loop_end\n#endif\n#if ( NUM_RECT_AREA_LIGHTS > 0 ) && defined( RE_Direct_RectArea )\n	RectAreaLight rectAreaLight;\n	#pragma unroll_loop_start\n	for ( int i = 0; i < NUM_RECT_AREA_LIGHTS; i ++ ) {\n		rectAreaLight = rectAreaLights[ i ];\n		RE_Direct_RectArea( rectAreaLight, geometryPosition, geometryNormal, geometryViewDir, geometryClearcoatNormal, material, reflectedLight );\n	}\n	#pragma unroll_loop_end\n#endif\n#if defined( RE_IndirectDiffuse )\n	vec3 iblIrradiance = vec3( 0.0 );\n	vec3 irradiance = getAmbientLightIrradiance( ambientLightColor );\n	#if defined( USE_LIGHT_PROBES )\n		irradiance += getLightProbeIrradiance( lightProbe, geometryNormal );\n	#endif\n	#if ( NUM_HEMI_LIGHTS > 0 )\n		#pragma unroll_loop_start\n		for ( int i = 0; i < NUM_HEMI_LIGHTS; i ++ ) {\n			irradiance += getHemisphereLightIrradiance( hemisphereLights[ i ], geometryNormal );\n		}\n		#pragma unroll_loop_end\n	#endif\n#endif\n#if defined( RE_IndirectSpecular )\n	vec3 radiance = vec3( 0.0 );\n	vec3 clearcoatRadiance = vec3( 0.0 );\n#endif", lights_fragment_maps: "#if defined( RE_IndirectDiffuse )\n	#ifdef USE_LIGHTMAP\n		vec4 lightMapTexel = texture2D( lightMap, vLightMapUv );\n		vec3 lightMapIrradiance = lightMapTexel.rgb * lightMapIntensity;\n		irradiance += lightMapIrradiance;\n	#endif\n	#if defined( USE_ENVMAP ) && defined( STANDARD ) && defined( ENVMAP_TYPE_CUBE_UV )\n		iblIrradiance += getIBLIrradiance( geometryNormal );\n	#endif\n#endif\n#if defined( USE_ENVMAP ) && defined( RE_IndirectSpecular )\n	#ifdef USE_ANISOTROPY\n		radiance += getIBLAnisotropyRadiance( geometryViewDir, geometryNormal, material.roughness, material.anisotropyB, material.anisotropy );\n	#else\n		radiance += getIBLRadiance( geometryViewDir, geometryNormal, material.roughness );\n	#endif\n	#ifdef USE_CLEARCOAT\n		clearcoatRadiance += getIBLRadiance( geometryViewDir, geometryClearcoatNormal, material.clearcoatRoughness );\n	#endif\n#endif", lights_fragment_end: "#if defined( RE_IndirectDiffuse )\n	RE_IndirectDiffuse( irradiance, geometryPosition, geometryNormal, geometryViewDir, geometryClearcoatNormal, material, reflectedLight );\n#endif\n#if defined( RE_IndirectSpecular )\n	RE_IndirectSpecular( radiance, iblIrradiance, clearcoatRadiance, geometryPosition, geometryNormal, geometryViewDir, geometryClearcoatNormal, material, reflectedLight );\n#endif", logdepthbuf_fragment: "#if defined( USE_LOGDEPTHBUF ) && defined( USE_LOGDEPTHBUF_EXT )\n	gl_FragDepthEXT = vIsPerspective == 0.0 ? gl_FragCoord.z : log2( vFragDepth ) * logDepthBufFC * 0.5;\n#endif", logdepthbuf_pars_fragment: "#if defined( USE_LOGDEPTHBUF ) && defined( USE_LOGDEPTHBUF_EXT )\n	uniform float logDepthBufFC;\n	varying float vFragDepth;\n	varying float vIsPerspective;\n#endif", logdepthbuf_pars_vertex: "#ifdef USE_LOGDEPTHBUF\n	#ifdef USE_LOGDEPTHBUF_EXT\n		varying float vFragDepth;\n		varying float vIsPerspective;\n	#else\n		uniform float logDepthBufFC;\n	#endif\n#endif", logdepthbuf_vertex: "#ifdef USE_LOGDEPTHBUF\n	#ifdef USE_LOGDEPTHBUF_EXT\n		vFragDepth = 1.0 + gl_Position.w;\n		vIsPerspective = float( isPerspectiveMatrix( projectionMatrix ) );\n	#else\n		if ( isPerspectiveMatrix( projectionMatrix ) ) {\n			gl_Position.z = log2( max( EPSILON, gl_Position.w + 1.0 ) ) * logDepthBufFC - 1.0;\n			gl_Position.z *= gl_Position.w;\n		}\n	#endif\n#endif", map_fragment: "#ifdef USE_MAP\n	vec4 sampledDiffuseColor = texture2D( map, vMapUv );\n	#ifdef DECODE_VIDEO_TEXTURE\n		sampledDiffuseColor = vec4( mix( pow( sampledDiffuseColor.rgb * 0.9478672986 + vec3( 0.0521327014 ), vec3( 2.4 ) ), sampledDiffuseColor.rgb * 0.0773993808, vec3( lessThanEqual( sampledDiffuseColor.rgb, vec3( 0.04045 ) ) ) ), sampledDiffuseColor.w );\n	\n	#endif\n	diffuseColor *= sampledDiffuseColor;\n#endif", map_pars_fragment: "#ifdef USE_MAP\n	uniform sampler2D map;\n#endif", map_particle_fragment: "#if defined( USE_MAP ) || defined( USE_ALPHAMAP )\n	#if defined( USE_POINTS_UV )\n		vec2 uv = vUv;\n	#else\n		vec2 uv = ( uvTransform * vec3( gl_PointCoord.x, 1.0 - gl_PointCoord.y, 1 ) ).xy;\n	#endif\n#endif\n#ifdef USE_MAP\n	diffuseColor *= texture2D( map, uv );\n#endif\n#ifdef USE_ALPHAMAP\n	diffuseColor.a *= texture2D( alphaMap, uv ).g;\n#endif", map_particle_pars_fragment: "#if defined( USE_POINTS_UV )\n	varying vec2 vUv;\n#else\n	#if defined( USE_MAP ) || defined( USE_ALPHAMAP )\n		uniform mat3 uvTransform;\n	#endif\n#endif\n#ifdef USE_MAP\n	uniform sampler2D map;\n#endif\n#ifdef USE_ALPHAMAP\n	uniform sampler2D alphaMap;\n#endif", metalnessmap_fragment: "float metalnessFactor = metalness;\n#ifdef USE_METALNESSMAP\n	vec4 texelMetalness = texture2D( metalnessMap, vMetalnessMapUv );\n	metalnessFactor *= texelMetalness.b;\n#endif", metalnessmap_pars_fragment: "#ifdef USE_METALNESSMAP\n	uniform sampler2D metalnessMap;\n#endif", morphcolor_vertex: "#if defined( USE_MORPHCOLORS ) && defined( MORPHTARGETS_TEXTURE )\n	vColor *= morphTargetBaseInfluence;\n	for ( int i = 0; i < MORPHTARGETS_COUNT; i ++ ) {\n		#if defined( USE_COLOR_ALPHA )\n			if ( morphTargetInfluences[ i ] != 0.0 ) vColor += getMorph( gl_VertexID, i, 2 ) * morphTargetInfluences[ i ];\n		#elif defined( USE_COLOR )\n			if ( morphTargetInfluences[ i ] != 0.0 ) vColor += getMorph( gl_VertexID, i, 2 ).rgb * morphTargetInfluences[ i ];\n		#endif\n	}\n#endif", morphnormal_vertex: "#ifdef USE_MORPHNORMALS\n	objectNormal *= morphTargetBaseInfluence;\n	#ifdef MORPHTARGETS_TEXTURE\n		for ( int i = 0; i < MORPHTARGETS_COUNT; i ++ ) {\n			if ( morphTargetInfluences[ i ] != 0.0 ) objectNormal += getMorph( gl_VertexID, i, 1 ).xyz * morphTargetInfluences[ i ];\n		}\n	#else\n		objectNormal += morphNormal0 * morphTargetInfluences[ 0 ];\n		objectNormal += morphNormal1 * morphTargetInfluences[ 1 ];\n		objectNormal += morphNormal2 * morphTargetInfluences[ 2 ];\n		objectNormal += morphNormal3 * morphTargetInfluences[ 3 ];\n	#endif\n#endif", morphtarget_pars_vertex: "#ifdef USE_MORPHTARGETS\n	uniform float morphTargetBaseInfluence;\n	#ifdef MORPHTARGETS_TEXTURE\n		uniform float morphTargetInfluences[ MORPHTARGETS_COUNT ];\n		uniform sampler2DArray morphTargetsTexture;\n		uniform ivec2 morphTargetsTextureSize;\n		vec4 getMorph( const in int vertexIndex, const in int morphTargetIndex, const in int offset ) {\n			int texelIndex = vertexIndex * MORPHTARGETS_TEXTURE_STRIDE + offset;\n			int y = texelIndex / morphTargetsTextureSize.x;\n			int x = texelIndex - y * morphTargetsTextureSize.x;\n			ivec3 morphUV = ivec3( x, y, morphTargetIndex );\n			return texelFetch( morphTargetsTexture, morphUV, 0 );\n		}\n	#else\n		#ifndef USE_MORPHNORMALS\n			uniform float morphTargetInfluences[ 8 ];\n		#else\n			uniform float morphTargetInfluences[ 4 ];\n		#endif\n	#endif\n#endif", morphtarget_vertex: "#ifdef USE_MORPHTARGETS\n	transformed *= morphTargetBaseInfluence;\n	#ifdef MORPHTARGETS_TEXTURE\n		for ( int i = 0; i < MORPHTARGETS_COUNT; i ++ ) {\n			if ( morphTargetInfluences[ i ] != 0.0 ) transformed += getMorph( gl_VertexID, i, 0 ).xyz * morphTargetInfluences[ i ];\n		}\n	#else\n		transformed += morphTarget0 * morphTargetInfluences[ 0 ];\n		transformed += morphTarget1 * morphTargetInfluences[ 1 ];\n		transformed += morphTarget2 * morphTargetInfluences[ 2 ];\n		transformed += morphTarget3 * morphTargetInfluences[ 3 ];\n		#ifndef USE_MORPHNORMALS\n			transformed += morphTarget4 * morphTargetInfluences[ 4 ];\n			transformed += morphTarget5 * morphTargetInfluences[ 5 ];\n			transformed += morphTarget6 * morphTargetInfluences[ 6 ];\n			transformed += morphTarget7 * morphTargetInfluences[ 7 ];\n		#endif\n	#endif\n#endif", normal_fragment_begin: "float faceDirection = gl_FrontFacing ? 1.0 : - 1.0;\n#ifdef FLAT_SHADED\n	vec3 fdx = dFdx( vViewPosition );\n	vec3 fdy = dFdy( vViewPosition );\n	vec3 normal = normalize( cross( fdx, fdy ) );\n#else\n	vec3 normal = normalize( vNormal );\n	#ifdef DOUBLE_SIDED\n		normal *= faceDirection;\n	#endif\n#endif\n#if defined( USE_NORMALMAP_TANGENTSPACE ) || defined( USE_CLEARCOAT_NORMALMAP ) || defined( USE_ANISOTROPY )\n	#ifdef USE_TANGENT\n		mat3 tbn = mat3( normalize( vTangent ), normalize( vBitangent ), normal );\n	#else\n		mat3 tbn = getTangentFrame( - vViewPosition, normal,\n		#if defined( USE_NORMALMAP )\n			vNormalMapUv\n		#elif defined( USE_CLEARCOAT_NORMALMAP )\n			vClearcoatNormalMapUv\n		#else\n			vUv\n		#endif\n		);\n	#endif\n	#if defined( DOUBLE_SIDED ) && ! defined( FLAT_SHADED )\n		tbn[0] *= faceDirection;\n		tbn[1] *= faceDirection;\n	#endif\n#endif\n#ifdef USE_CLEARCOAT_NORMALMAP\n	#ifdef USE_TANGENT\n		mat3 tbn2 = mat3( normalize( vTangent ), normalize( vBitangent ), normal );\n	#else\n		mat3 tbn2 = getTangentFrame( - vViewPosition, normal, vClearcoatNormalMapUv );\n	#endif\n	#if defined( DOUBLE_SIDED ) && ! defined( FLAT_SHADED )\n		tbn2[0] *= faceDirection;\n		tbn2[1] *= faceDirection;\n	#endif\n#endif\nvec3 nonPerturbedNormal = normal;", normal_fragment_maps: "#ifdef USE_NORMALMAP_OBJECTSPACE\n	normal = texture2D( normalMap, vNormalMapUv ).xyz * 2.0 - 1.0;\n	#ifdef FLIP_SIDED\n		normal = - normal;\n	#endif\n	#ifdef DOUBLE_SIDED\n		normal = normal * faceDirection;\n	#endif\n	normal = normalize( normalMatrix * normal );\n#elif defined( USE_NORMALMAP_TANGENTSPACE )\n	vec3 mapN = texture2D( normalMap, vNormalMapUv ).xyz * 2.0 - 1.0;\n	mapN.xy *= normalScale;\n	normal = normalize( tbn * mapN );\n#elif defined( USE_BUMPMAP )\n	normal = perturbNormalArb( - vViewPosition, normal, dHdxy_fwd(), faceDirection );\n#endif", normal_pars_fragment: "#ifndef FLAT_SHADED\n	varying vec3 vNormal;\n	#ifdef USE_TANGENT\n		varying vec3 vTangent;\n		varying vec3 vBitangent;\n	#endif\n#endif", normal_pars_vertex: "#ifndef FLAT_SHADED\n	varying vec3 vNormal;\n	#ifdef USE_TANGENT\n		varying vec3 vTangent;\n		varying vec3 vBitangent;\n	#endif\n#endif", normal_vertex: "#ifndef FLAT_SHADED\n	vNormal = normalize( transformedNormal );\n	#ifdef USE_TANGENT\n		vTangent = normalize( transformedTangent );\n		vBitangent = normalize( cross( vNormal, vTangent ) * tangent.w );\n	#endif\n#endif", normalmap_pars_fragment: "#ifdef USE_NORMALMAP\n	uniform sampler2D normalMap;\n	uniform vec2 normalScale;\n#endif\n#ifdef USE_NORMALMAP_OBJECTSPACE\n	uniform mat3 normalMatrix;\n#endif\n#if ! defined ( USE_TANGENT ) && ( defined ( USE_NORMALMAP_TANGENTSPACE ) || defined ( USE_CLEARCOAT_NORMALMAP ) || defined( USE_ANISOTROPY ) )\n	mat3 getTangentFrame( vec3 eye_pos, vec3 surf_norm, vec2 uv ) {\n		vec3 q0 = dFdx( eye_pos.xyz );\n		vec3 q1 = dFdy( eye_pos.xyz );\n		vec2 st0 = dFdx( uv.st );\n		vec2 st1 = dFdy( uv.st );\n		vec3 N = surf_norm;\n		vec3 q1perp = cross( q1, N );\n		vec3 q0perp = cross( N, q0 );\n		vec3 T = q1perp * st0.x + q0perp * st1.x;\n		vec3 B = q1perp * st0.y + q0perp * st1.y;\n		float det = max( dot( T, T ), dot( B, B ) );\n		float scale = ( det == 0.0 ) ? 0.0 : inversesqrt( det );\n		return mat3( T * scale, B * scale, N );\n	}\n#endif", clearcoat_normal_fragment_begin: "#ifdef USE_CLEARCOAT\n	vec3 clearcoatNormal = nonPerturbedNormal;\n#endif", clearcoat_normal_fragment_maps: "#ifdef USE_CLEARCOAT_NORMALMAP\n	vec3 clearcoatMapN = texture2D( clearcoatNormalMap, vClearcoatNormalMapUv ).xyz * 2.0 - 1.0;\n	clearcoatMapN.xy *= clearcoatNormalScale;\n	clearcoatNormal = normalize( tbn2 * clearcoatMapN );\n#endif", clearcoat_pars_fragment: "#ifdef USE_CLEARCOATMAP\n	uniform sampler2D clearcoatMap;\n#endif\n#ifdef USE_CLEARCOAT_NORMALMAP\n	uniform sampler2D clearcoatNormalMap;\n	uniform vec2 clearcoatNormalScale;\n#endif\n#ifdef USE_CLEARCOAT_ROUGHNESSMAP\n	uniform sampler2D clearcoatRoughnessMap;\n#endif", iridescence_pars_fragment: "#ifdef USE_IRIDESCENCEMAP\n	uniform sampler2D iridescenceMap;\n#endif\n#ifdef USE_IRIDESCENCE_THICKNESSMAP\n	uniform sampler2D iridescenceThicknessMap;\n#endif", opaque_fragment: "#ifdef OPAQUE\ndiffuseColor.a = 1.0;\n#endif\n#ifdef USE_TRANSMISSION\ndiffuseColor.a *= material.transmissionAlpha;\n#endif\ngl_FragColor = vec4( outgoingLight, diffuseColor.a );", packing: "vec3 packNormalToRGB( const in vec3 normal ) {\n	return normalize( normal ) * 0.5 + 0.5;\n}\nvec3 unpackRGBToNormal( const in vec3 rgb ) {\n	return 2.0 * rgb.xyz - 1.0;\n}\nconst float PackUpscale = 256. / 255.;const float UnpackDownscale = 255. / 256.;\nconst vec3 PackFactors = vec3( 256. * 256. * 256., 256. * 256., 256. );\nconst vec4 UnpackFactors = UnpackDownscale / vec4( PackFactors, 1. );\nconst float ShiftRight8 = 1. / 256.;\nvec4 packDepthToRGBA( const in float v ) {\n	vec4 r = vec4( fract( v * PackFactors ), v );\n	r.yzw -= r.xyz * ShiftRight8;	return r * PackUpscale;\n}\nfloat unpackRGBAToDepth( const in vec4 v ) {\n	return dot( v, UnpackFactors );\n}\nvec2 packDepthToRG( in highp float v ) {\n	return packDepthToRGBA( v ).yx;\n}\nfloat unpackRGToDepth( const in highp vec2 v ) {\n	return unpackRGBAToDepth( vec4( v.xy, 0.0, 0.0 ) );\n}\nvec4 pack2HalfToRGBA( vec2 v ) {\n	vec4 r = vec4( v.x, fract( v.x * 255.0 ), v.y, fract( v.y * 255.0 ) );\n	return vec4( r.x - r.y / 255.0, r.y, r.z - r.w / 255.0, r.w );\n}\nvec2 unpackRGBATo2Half( vec4 v ) {\n	return vec2( v.x + ( v.y / 255.0 ), v.z + ( v.w / 255.0 ) );\n}\nfloat viewZToOrthographicDepth( const in float viewZ, const in float near, const in float far ) {\n	return ( viewZ + near ) / ( near - far );\n}\nfloat orthographicDepthToViewZ( const in float depth, const in float near, const in float far ) {\n	return depth * ( near - far ) - near;\n}\nfloat viewZToPerspectiveDepth( const in float viewZ, const in float near, const in float far ) {\n	return ( ( near + viewZ ) * far ) / ( ( far - near ) * viewZ );\n}\nfloat perspectiveDepthToViewZ( const in float depth, const in float near, const in float far ) {\n	return ( near * far ) / ( ( far - near ) * depth - far );\n}", premultiplied_alpha_fragment: "#ifdef PREMULTIPLIED_ALPHA\n	gl_FragColor.rgb *= gl_FragColor.a;\n#endif", project_vertex: "vec4 mvPosition = vec4( transformed, 1.0 );\n#ifdef USE_BATCHING\n	mvPosition = batchingMatrix * mvPosition;\n#endif\n#ifdef USE_INSTANCING\n	mvPosition = instanceMatrix * mvPosition;\n#endif\nmvPosition = modelViewMatrix * mvPosition;\ngl_Position = projectionMatrix * mvPosition;", dithering_fragment: "#ifdef DITHERING\n	gl_FragColor.rgb = dithering( gl_FragColor.rgb );\n#endif", dithering_pars_fragment: "#ifdef DITHERING\n	vec3 dithering( vec3 color ) {\n		float grid_position = rand( gl_FragCoord.xy );\n		vec3 dither_shift_RGB = vec3( 0.25 / 255.0, -0.25 / 255.0, 0.25 / 255.0 );\n		dither_shift_RGB = mix( 2.0 * dither_shift_RGB, -2.0 * dither_shift_RGB, grid_position );\n		return color + dither_shift_RGB;\n	}\n#endif", roughnessmap_fragment: "float roughnessFactor = roughness;\n#ifdef USE_ROUGHNESSMAP\n	vec4 texelRoughness = texture2D( roughnessMap, vRoughnessMapUv );\n	roughnessFactor *= texelRoughness.g;\n#endif", roughnessmap_pars_fragment: "#ifdef USE_ROUGHNESSMAP\n	uniform sampler2D roughnessMap;\n#endif", shadowmap_pars_fragment: "#if NUM_SPOT_LIGHT_COORDS > 0\n	varying vec4 vSpotLightCoord[ NUM_SPOT_LIGHT_COORDS ];\n#endif\n#if NUM_SPOT_LIGHT_MAPS > 0\n	uniform sampler2D spotLightMap[ NUM_SPOT_LIGHT_MAPS ];\n#endif\n#ifdef USE_SHADOWMAP\n	#if NUM_DIR_LIGHT_SHADOWS > 0\n		uniform sampler2D directionalShadowMap[ NUM_DIR_LIGHT_SHADOWS ];\n		varying vec4 vDirectionalShadowCoord[ NUM_DIR_LIGHT_SHADOWS ];\n		struct DirectionalLightShadow {\n			float shadowBias;\n			float shadowNormalBias;\n			float shadowRadius;\n			vec2 shadowMapSize;\n		};\n		uniform DirectionalLightShadow directionalLightShadows[ NUM_DIR_LIGHT_SHADOWS ];\n	#endif\n	#if NUM_SPOT_LIGHT_SHADOWS > 0\n		uniform sampler2D spotShadowMap[ NUM_SPOT_LIGHT_SHADOWS ];\n		struct SpotLightShadow {\n			float shadowBias;\n			float shadowNormalBias;\n			float shadowRadius;\n			vec2 shadowMapSize;\n		};\n		uniform SpotLightShadow spotLightShadows[ NUM_SPOT_LIGHT_SHADOWS ];\n	#endif\n	#if NUM_POINT_LIGHT_SHADOWS > 0\n		uniform sampler2D pointShadowMap[ NUM_POINT_LIGHT_SHADOWS ];\n		varying vec4 vPointShadowCoord[ NUM_POINT_LIGHT_SHADOWS ];\n		struct PointLightShadow {\n			float shadowBias;\n			float shadowNormalBias;\n			float shadowRadius;\n			vec2 shadowMapSize;\n			float shadowCameraNear;\n			float shadowCameraFar;\n		};\n		uniform PointLightShadow pointLightShadows[ NUM_POINT_LIGHT_SHADOWS ];\n	#endif\n	float texture2DCompare( sampler2D depths, vec2 uv, float compare ) {\n		return step( compare, unpackRGBAToDepth( texture2D( depths, uv ) ) );\n	}\n	vec2 texture2DDistribution( sampler2D shadow, vec2 uv ) {\n		return unpackRGBATo2Half( texture2D( shadow, uv ) );\n	}\n	float VSMShadow (sampler2D shadow, vec2 uv, float compare ){\n		float occlusion = 1.0;\n		vec2 distribution = texture2DDistribution( shadow, uv );\n		float hard_shadow = step( compare , distribution.x );\n		if (hard_shadow != 1.0 ) {\n			float distance = compare - distribution.x ;\n			float variance = max( 0.00000, distribution.y * distribution.y );\n			float softness_probability = variance / (variance + distance * distance );			softness_probability = clamp( ( softness_probability - 0.3 ) / ( 0.95 - 0.3 ), 0.0, 1.0 );			occlusion = clamp( max( hard_shadow, softness_probability ), 0.0, 1.0 );\n		}\n		return occlusion;\n	}\n	float getShadow( sampler2D shadowMap, vec2 shadowMapSize, float shadowBias, float shadowRadius, vec4 shadowCoord ) {\n		float shadow = 1.0;\n		shadowCoord.xyz /= shadowCoord.w;\n		shadowCoord.z += shadowBias;\n		bool inFrustum = shadowCoord.x >= 0.0 && shadowCoord.x <= 1.0 && shadowCoord.y >= 0.0 && shadowCoord.y <= 1.0;\n		bool frustumTest = inFrustum && shadowCoord.z <= 1.0;\n		if ( frustumTest ) {\n		#if defined( SHADOWMAP_TYPE_PCF )\n			vec2 texelSize = vec2( 1.0 ) / shadowMapSize;\n			float dx0 = - texelSize.x * shadowRadius;\n			float dy0 = - texelSize.y * shadowRadius;\n			float dx1 = + texelSize.x * shadowRadius;\n			float dy1 = + texelSize.y * shadowRadius;\n			float dx2 = dx0 / 2.0;\n			float dy2 = dy0 / 2.0;\n			float dx3 = dx1 / 2.0;\n			float dy3 = dy1 / 2.0;\n			shadow = (\n				texture2DCompare( shadowMap, shadowCoord.xy + vec2( dx0, dy0 ), shadowCoord.z ) +\n				texture2DCompare( shadowMap, shadowCoord.xy + vec2( 0.0, dy0 ), shadowCoord.z ) +\n				texture2DCompare( shadowMap, shadowCoord.xy + vec2( dx1, dy0 ), shadowCoord.z ) +\n				texture2DCompare( shadowMap, shadowCoord.xy + vec2( dx2, dy2 ), shadowCoord.z ) +\n				texture2DCompare( shadowMap, shadowCoord.xy + vec2( 0.0, dy2 ), shadowCoord.z ) +\n				texture2DCompare( shadowMap, shadowCoord.xy + vec2( dx3, dy2 ), shadowCoord.z ) +\n				texture2DCompare( shadowMap, shadowCoord.xy + vec2( dx0, 0.0 ), shadowCoord.z ) +\n				texture2DCompare( shadowMap, shadowCoord.xy + vec2( dx2, 0.0 ), shadowCoord.z ) +\n				texture2DCompare( shadowMap, shadowCoord.xy, shadowCoord.z ) +\n				texture2DCompare( shadowMap, shadowCoord.xy + vec2( dx3, 0.0 ), shadowCoord.z ) +\n				texture2DCompare( shadowMap, shadowCoord.xy + vec2( dx1, 0.0 ), shadowCoord.z ) +\n				texture2DCompare( shadowMap, shadowCoord.xy + vec2( dx2, dy3 ), shadowCoord.z ) +\n				texture2DCompare( shadowMap, shadowCoord.xy + vec2( 0.0, dy3 ), shadowCoord.z ) +\n				texture2DCompare( shadowMap, shadowCoord.xy + vec2( dx3, dy3 ), shadowCoord.z ) +\n				texture2DCompare( shadowMap, shadowCoord.xy + vec2( dx0, dy1 ), shadowCoord.z ) +\n				texture2DCompare( shadowMap, shadowCoord.xy + vec2( 0.0, dy1 ), shadowCoord.z ) +\n				texture2DCompare( shadowMap, shadowCoord.xy + vec2( dx1, dy1 ), shadowCoord.z )\n			) * ( 1.0 / 17.0 );\n		#elif defined( SHADOWMAP_TYPE_PCF_SOFT )\n			vec2 texelSize = vec2( 1.0 ) / shadowMapSize;\n			float dx = texelSize.x;\n			float dy = texelSize.y;\n			vec2 uv = shadowCoord.xy;\n			vec2 f = fract( uv * shadowMapSize + 0.5 );\n			uv -= f * texelSize;\n			shadow = (\n				texture2DCompare( shadowMap, uv, shadowCoord.z ) +\n				texture2DCompare( shadowMap, uv + vec2( dx, 0.0 ), shadowCoord.z ) +\n				texture2DCompare( shadowMap, uv + vec2( 0.0, dy ), shadowCoord.z ) +\n				texture2DCompare( shadowMap, uv + texelSize, shadowCoord.z ) +\n				mix( texture2DCompare( shadowMap, uv + vec2( -dx, 0.0 ), shadowCoord.z ),\n					 texture2DCompare( shadowMap, uv + vec2( 2.0 * dx, 0.0 ), shadowCoord.z ),\n					 f.x ) +\n				mix( texture2DCompare( shadowMap, uv + vec2( -dx, dy ), shadowCoord.z ),\n					 texture2DCompare( shadowMap, uv + vec2( 2.0 * dx, dy ), shadowCoord.z ),\n					 f.x ) +\n				mix( texture2DCompare( shadowMap, uv + vec2( 0.0, -dy ), shadowCoord.z ),\n					 texture2DCompare( shadowMap, uv + vec2( 0.0, 2.0 * dy ), shadowCoord.z ),\n					 f.y ) +\n				mix( texture2DCompare( shadowMap, uv + vec2( dx, -dy ), shadowCoord.z ),\n					 texture2DCompare( shadowMap, uv + vec2( dx, 2.0 * dy ), shadowCoord.z ),\n					 f.y ) +\n				mix( mix( texture2DCompare( shadowMap, uv + vec2( -dx, -dy ), shadowCoord.z ),\n						  texture2DCompare( shadowMap, uv + vec2( 2.0 * dx, -dy ), shadowCoord.z ),\n						  f.x ),\n					 mix( texture2DCompare( shadowMap, uv + vec2( -dx, 2.0 * dy ), shadowCoord.z ),\n						  texture2DCompare( shadowMap, uv + vec2( 2.0 * dx, 2.0 * dy ), shadowCoord.z ),\n						  f.x ),\n					 f.y )\n			) * ( 1.0 / 9.0 );\n		#elif defined( SHADOWMAP_TYPE_VSM )\n			shadow = VSMShadow( shadowMap, shadowCoord.xy, shadowCoord.z );\n		#else\n			shadow = texture2DCompare( shadowMap, shadowCoord.xy, shadowCoord.z );\n		#endif\n		}\n		return shadow;\n	}\n	vec2 cubeToUV( vec3 v, float texelSizeY ) {\n		vec3 absV = abs( v );\n		float scaleToCube = 1.0 / max( absV.x, max( absV.y, absV.z ) );\n		absV *= scaleToCube;\n		v *= scaleToCube * ( 1.0 - 2.0 * texelSizeY );\n		vec2 planar = v.xy;\n		float almostATexel = 1.5 * texelSizeY;\n		float almostOne = 1.0 - almostATexel;\n		if ( absV.z >= almostOne ) {\n			if ( v.z > 0.0 )\n				planar.x = 4.0 - v.x;\n		} else if ( absV.x >= almostOne ) {\n			float signX = sign( v.x );\n			planar.x = v.z * signX + 2.0 * signX;\n		} else if ( absV.y >= almostOne ) {\n			float signY = sign( v.y );\n			planar.x = v.x + 2.0 * signY + 2.0;\n			planar.y = v.z * signY - 2.0;\n		}\n		return vec2( 0.125, 0.25 ) * planar + vec2( 0.375, 0.75 );\n	}\n	float getPointShadow( sampler2D shadowMap, vec2 shadowMapSize, float shadowBias, float shadowRadius, vec4 shadowCoord, float shadowCameraNear, float shadowCameraFar ) {\n		vec2 texelSize = vec2( 1.0 ) / ( shadowMapSize * vec2( 4.0, 2.0 ) );\n		vec3 lightToPosition = shadowCoord.xyz;\n		float dp = ( length( lightToPosition ) - shadowCameraNear ) / ( shadowCameraFar - shadowCameraNear );		dp += shadowBias;\n		vec3 bd3D = normalize( lightToPosition );\n		#if defined( SHADOWMAP_TYPE_PCF ) || defined( SHADOWMAP_TYPE_PCF_SOFT ) || defined( SHADOWMAP_TYPE_VSM )\n			vec2 offset = vec2( - 1, 1 ) * shadowRadius * texelSize.y;\n			return (\n				texture2DCompare( shadowMap, cubeToUV( bd3D + offset.xyy, texelSize.y ), dp ) +\n				texture2DCompare( shadowMap, cubeToUV( bd3D + offset.yyy, texelSize.y ), dp ) +\n				texture2DCompare( shadowMap, cubeToUV( bd3D + offset.xyx, texelSize.y ), dp ) +\n				texture2DCompare( shadowMap, cubeToUV( bd3D + offset.yyx, texelSize.y ), dp ) +\n				texture2DCompare( shadowMap, cubeToUV( bd3D, texelSize.y ), dp ) +\n				texture2DCompare( shadowMap, cubeToUV( bd3D + offset.xxy, texelSize.y ), dp ) +\n				texture2DCompare( shadowMap, cubeToUV( bd3D + offset.yxy, texelSize.y ), dp ) +\n				texture2DCompare( shadowMap, cubeToUV( bd3D + offset.xxx, texelSize.y ), dp ) +\n				texture2DCompare( shadowMap, cubeToUV( bd3D + offset.yxx, texelSize.y ), dp )\n			) * ( 1.0 / 9.0 );\n		#else\n			return texture2DCompare( shadowMap, cubeToUV( bd3D, texelSize.y ), dp );\n		#endif\n	}\n#endif", shadowmap_pars_vertex: "#if NUM_SPOT_LIGHT_COORDS > 0\n	uniform mat4 spotLightMatrix[ NUM_SPOT_LIGHT_COORDS ];\n	varying vec4 vSpotLightCoord[ NUM_SPOT_LIGHT_COORDS ];\n#endif\n#ifdef USE_SHADOWMAP\n	#if NUM_DIR_LIGHT_SHADOWS > 0\n		uniform mat4 directionalShadowMatrix[ NUM_DIR_LIGHT_SHADOWS ];\n		varying vec4 vDirectionalShadowCoord[ NUM_DIR_LIGHT_SHADOWS ];\n		struct DirectionalLightShadow {\n			float shadowBias;\n			float shadowNormalBias;\n			float shadowRadius;\n			vec2 shadowMapSize;\n		};\n		uniform DirectionalLightShadow directionalLightShadows[ NUM_DIR_LIGHT_SHADOWS ];\n	#endif\n	#if NUM_SPOT_LIGHT_SHADOWS > 0\n		struct SpotLightShadow {\n			float shadowBias;\n			float shadowNormalBias;\n			float shadowRadius;\n			vec2 shadowMapSize;\n		};\n		uniform SpotLightShadow spotLightShadows[ NUM_SPOT_LIGHT_SHADOWS ];\n	#endif\n	#if NUM_POINT_LIGHT_SHADOWS > 0\n		uniform mat4 pointShadowMatrix[ NUM_POINT_LIGHT_SHADOWS ];\n		varying vec4 vPointShadowCoord[ NUM_POINT_LIGHT_SHADOWS ];\n		struct PointLightShadow {\n			float shadowBias;\n			float shadowNormalBias;\n			float shadowRadius;\n			vec2 shadowMapSize;\n			float shadowCameraNear;\n			float shadowCameraFar;\n		};\n		uniform PointLightShadow pointLightShadows[ NUM_POINT_LIGHT_SHADOWS ];\n	#endif\n#endif", shadowmap_vertex: "#if ( defined( USE_SHADOWMAP ) && ( NUM_DIR_LIGHT_SHADOWS > 0 || NUM_POINT_LIGHT_SHADOWS > 0 ) ) || ( NUM_SPOT_LIGHT_COORDS > 0 )\n	vec3 shadowWorldNormal = inverseTransformDirection( transformedNormal, viewMatrix );\n	vec4 shadowWorldPosition;\n#endif\n#if defined( USE_SHADOWMAP )\n	#if NUM_DIR_LIGHT_SHADOWS > 0\n		#pragma unroll_loop_start\n		for ( int i = 0; i < NUM_DIR_LIGHT_SHADOWS; i ++ ) {\n			shadowWorldPosition = worldPosition + vec4( shadowWorldNormal * directionalLightShadows[ i ].shadowNormalBias, 0 );\n			vDirectionalShadowCoord[ i ] = directionalShadowMatrix[ i ] * shadowWorldPosition;\n		}\n		#pragma unroll_loop_end\n	#endif\n	#if NUM_POINT_LIGHT_SHADOWS > 0\n		#pragma unroll_loop_start\n		for ( int i = 0; i < NUM_POINT_LIGHT_SHADOWS; i ++ ) {\n			shadowWorldPosition = worldPosition + vec4( shadowWorldNormal * pointLightShadows[ i ].shadowNormalBias, 0 );\n			vPointShadowCoord[ i ] = pointShadowMatrix[ i ] * shadowWorldPosition;\n		}\n		#pragma unroll_loop_end\n	#endif\n#endif\n#if NUM_SPOT_LIGHT_COORDS > 0\n	#pragma unroll_loop_start\n	for ( int i = 0; i < NUM_SPOT_LIGHT_COORDS; i ++ ) {\n		shadowWorldPosition = worldPosition;\n		#if ( defined( USE_SHADOWMAP ) && UNROLLED_LOOP_INDEX < NUM_SPOT_LIGHT_SHADOWS )\n			shadowWorldPosition.xyz += shadowWorldNormal * spotLightShadows[ i ].shadowNormalBias;\n		#endif\n		vSpotLightCoord[ i ] = spotLightMatrix[ i ] * shadowWorldPosition;\n	}\n	#pragma unroll_loop_end\n#endif", shadowmask_pars_fragment: "float getShadowMask() {\n	float shadow = 1.0;\n	#ifdef USE_SHADOWMAP\n	#if NUM_DIR_LIGHT_SHADOWS > 0\n	DirectionalLightShadow directionalLight;\n	#pragma unroll_loop_start\n	for ( int i = 0; i < NUM_DIR_LIGHT_SHADOWS; i ++ ) {\n		directionalLight = directionalLightShadows[ i ];\n		shadow *= receiveShadow ? getShadow( directionalShadowMap[ i ], directionalLight.shadowMapSize, directionalLight.shadowBias, directionalLight.shadowRadius, vDirectionalShadowCoord[ i ] ) : 1.0;\n	}\n	#pragma unroll_loop_end\n	#endif\n	#if NUM_SPOT_LIGHT_SHADOWS > 0\n	SpotLightShadow spotLight;\n	#pragma unroll_loop_start\n	for ( int i = 0; i < NUM_SPOT_LIGHT_SHADOWS; i ++ ) {\n		spotLight = spotLightShadows[ i ];\n		shadow *= receiveShadow ? getShadow( spotShadowMap[ i ], spotLight.shadowMapSize, spotLight.shadowBias, spotLight.shadowRadius, vSpotLightCoord[ i ] ) : 1.0;\n	}\n	#pragma unroll_loop_end\n	#endif\n	#if NUM_POINT_LIGHT_SHADOWS > 0\n	PointLightShadow pointLight;\n	#pragma unroll_loop_start\n	for ( int i = 0; i < NUM_POINT_LIGHT_SHADOWS; i ++ ) {\n		pointLight = pointLightShadows[ i ];\n		shadow *= receiveShadow ? getPointShadow( pointShadowMap[ i ], pointLight.shadowMapSize, pointLight.shadowBias, pointLight.shadowRadius, vPointShadowCoord[ i ], pointLight.shadowCameraNear, pointLight.shadowCameraFar ) : 1.0;\n	}\n	#pragma unroll_loop_end\n	#endif\n	#endif\n	return shadow;\n}", skinbase_vertex: "#ifdef USE_SKINNING\n	mat4 boneMatX = getBoneMatrix( skinIndex.x );\n	mat4 boneMatY = getBoneMatrix( skinIndex.y );\n	mat4 boneMatZ = getBoneMatrix( skinIndex.z );\n	mat4 boneMatW = getBoneMatrix( skinIndex.w );\n#endif", skinning_pars_vertex: "#ifdef USE_SKINNING\n	uniform mat4 bindMatrix;\n	uniform mat4 bindMatrixInverse;\n	uniform highp sampler2D boneTexture;\n	mat4 getBoneMatrix( const in float i ) {\n		int size = textureSize( boneTexture, 0 ).x;\n		int j = int( i ) * 4;\n		int x = j % size;\n		int y = j / size;\n		vec4 v1 = texelFetch( boneTexture, ivec2( x, y ), 0 );\n		vec4 v2 = texelFetch( boneTexture, ivec2( x + 1, y ), 0 );\n		vec4 v3 = texelFetch( boneTexture, ivec2( x + 2, y ), 0 );\n		vec4 v4 = texelFetch( boneTexture, ivec2( x + 3, y ), 0 );\n		return mat4( v1, v2, v3, v4 );\n	}\n#endif", skinning_vertex: "#ifdef USE_SKINNING\n	vec4 skinVertex = bindMatrix * vec4( transformed, 1.0 );\n	vec4 skinned = vec4( 0.0 );\n	skinned += boneMatX * skinVertex * skinWeight.x;\n	skinned += boneMatY * skinVertex * skinWeight.y;\n	skinned += boneMatZ * skinVertex * skinWeight.z;\n	skinned += boneMatW * skinVertex * skinWeight.w;\n	transformed = ( bindMatrixInverse * skinned ).xyz;\n#endif", skinnormal_vertex: "#ifdef USE_SKINNING\n	mat4 skinMatrix = mat4( 0.0 );\n	skinMatrix += skinWeight.x * boneMatX;\n	skinMatrix += skinWeight.y * boneMatY;\n	skinMatrix += skinWeight.z * boneMatZ;\n	skinMatrix += skinWeight.w * boneMatW;\n	skinMatrix = bindMatrixInverse * skinMatrix * bindMatrix;\n	objectNormal = vec4( skinMatrix * vec4( objectNormal, 0.0 ) ).xyz;\n	#ifdef USE_TANGENT\n		objectTangent = vec4( skinMatrix * vec4( objectTangent, 0.0 ) ).xyz;\n	#endif\n#endif", specularmap_fragment: "float specularStrength;\n#ifdef USE_SPECULARMAP\n	vec4 texelSpecular = texture2D( specularMap, vSpecularMapUv );\n	specularStrength = texelSpecular.r;\n#else\n	specularStrength = 1.0;\n#endif", specularmap_pars_fragment: "#ifdef USE_SPECULARMAP\n	uniform sampler2D specularMap;\n#endif", tonemapping_fragment: "#if defined( TONE_MAPPING )\n	gl_FragColor.rgb = toneMapping( gl_FragColor.rgb );\n#endif", tonemapping_pars_fragment: "#ifndef saturate\n#define saturate( a ) clamp( a, 0.0, 1.0 )\n#endif\nuniform float toneMappingExposure;\nvec3 LinearToneMapping( vec3 color ) {\n	return saturate( toneMappingExposure * color );\n}\nvec3 ReinhardToneMapping( vec3 color ) {\n	color *= toneMappingExposure;\n	return saturate( color / ( vec3( 1.0 ) + color ) );\n}\nvec3 OptimizedCineonToneMapping( vec3 color ) {\n	color *= toneMappingExposure;\n	color = max( vec3( 0.0 ), color - 0.004 );\n	return pow( ( color * ( 6.2 * color + 0.5 ) ) / ( color * ( 6.2 * color + 1.7 ) + 0.06 ), vec3( 2.2 ) );\n}\nvec3 RRTAndODTFit( vec3 v ) {\n	vec3 a = v * ( v + 0.0245786 ) - 0.000090537;\n	vec3 b = v * ( 0.983729 * v + 0.4329510 ) + 0.238081;\n	return a / b;\n}\nvec3 ACESFilmicToneMapping( vec3 color ) {\n	const mat3 ACESInputMat = mat3(\n		vec3( 0.59719, 0.07600, 0.02840 ),		vec3( 0.35458, 0.90834, 0.13383 ),\n		vec3( 0.04823, 0.01566, 0.83777 )\n	);\n	const mat3 ACESOutputMat = mat3(\n		vec3(  1.60475, -0.10208, -0.00327 ),		vec3( -0.53108,  1.10813, -0.07276 ),\n		vec3( -0.07367, -0.00605,  1.07602 )\n	);\n	color *= toneMappingExposure / 0.6;\n	color = ACESInputMat * color;\n	color = RRTAndODTFit( color );\n	color = ACESOutputMat * color;\n	return saturate( color );\n}\nconst mat3 LINEAR_REC2020_TO_LINEAR_SRGB = mat3(\n	vec3( 1.6605, - 0.1246, - 0.0182 ),\n	vec3( - 0.5876, 1.1329, - 0.1006 ),\n	vec3( - 0.0728, - 0.0083, 1.1187 )\n);\nconst mat3 LINEAR_SRGB_TO_LINEAR_REC2020 = mat3(\n	vec3( 0.6274, 0.0691, 0.0164 ),\n	vec3( 0.3293, 0.9195, 0.0880 ),\n	vec3( 0.0433, 0.0113, 0.8956 )\n);\nvec3 agxDefaultContrastApprox( vec3 x ) {\n	vec3 x2 = x * x;\n	vec3 x4 = x2 * x2;\n	return + 15.5 * x4 * x2\n		- 40.14 * x4 * x\n		+ 31.96 * x4\n		- 6.868 * x2 * x\n		+ 0.4298 * x2\n		+ 0.1191 * x\n		- 0.00232;\n}\nvec3 AgXToneMapping( vec3 color ) {\n	const mat3 AgXInsetMatrix = mat3(\n		vec3( 0.856627153315983, 0.137318972929847, 0.11189821299995 ),\n		vec3( 0.0951212405381588, 0.761241990602591, 0.0767994186031903 ),\n		vec3( 0.0482516061458583, 0.101439036467562, 0.811302368396859 )\n	);\n	const mat3 AgXOutsetMatrix = mat3(\n		vec3( 1.1271005818144368, - 0.1413297634984383, - 0.14132976349843826 ),\n		vec3( - 0.11060664309660323, 1.157823702216272, - 0.11060664309660294 ),\n		vec3( - 0.016493938717834573, - 0.016493938717834257, 1.2519364065950405 )\n	);\n	const float AgxMinEv = - 12.47393;	const float AgxMaxEv = 4.026069;\n	color = LINEAR_SRGB_TO_LINEAR_REC2020 * color;\n	color *= toneMappingExposure;\n	color = AgXInsetMatrix * color;\n	color = max( color, 1e-10 );	color = log2( color );\n	color = ( color - AgxMinEv ) / ( AgxMaxEv - AgxMinEv );\n	color = clamp( color, 0.0, 1.0 );\n	color = agxDefaultContrastApprox( color );\n	color = AgXOutsetMatrix * color;\n	color = pow( max( vec3( 0.0 ), color ), vec3( 2.2 ) );\n	color = LINEAR_REC2020_TO_LINEAR_SRGB * color;\n	return color;\n}\nvec3 CustomToneMapping( vec3 color ) { return color; }", transmission_fragment: "#ifdef USE_TRANSMISSION\n	material.transmission = transmission;\n	material.transmissionAlpha = 1.0;\n	material.thickness = thickness;\n	material.attenuationDistance = attenuationDistance;\n	material.attenuationColor = attenuationColor;\n	#ifdef USE_TRANSMISSIONMAP\n		material.transmission *= texture2D( transmissionMap, vTransmissionMapUv ).r;\n	#endif\n	#ifdef USE_THICKNESSMAP\n		material.thickness *= texture2D( thicknessMap, vThicknessMapUv ).g;\n	#endif\n	vec3 pos = vWorldPosition;\n	vec3 v = normalize( cameraPosition - pos );\n	vec3 n = inverseTransformDirection( normal, viewMatrix );\n	vec4 transmitted = getIBLVolumeRefraction(\n		n, v, material.roughness, material.diffuseColor, material.specularColor, material.specularF90,\n		pos, modelMatrix, viewMatrix, projectionMatrix, material.ior, material.thickness,\n		material.attenuationColor, material.attenuationDistance );\n	material.transmissionAlpha = mix( material.transmissionAlpha, transmitted.a, material.transmission );\n	totalDiffuse = mix( totalDiffuse, transmitted.rgb, material.transmission );\n#endif", transmission_pars_fragment: "#ifdef USE_TRANSMISSION\n	uniform float transmission;\n	uniform float thickness;\n	uniform float attenuationDistance;\n	uniform vec3 attenuationColor;\n	#ifdef USE_TRANSMISSIONMAP\n		uniform sampler2D transmissionMap;\n	#endif\n	#ifdef USE_THICKNESSMAP\n		uniform sampler2D thicknessMap;\n	#endif\n	uniform vec2 transmissionSamplerSize;\n	uniform sampler2D transmissionSamplerMap;\n	uniform mat4 modelMatrix;\n	uniform mat4 projectionMatrix;\n	varying vec3 vWorldPosition;\n	float w0( float a ) {\n		return ( 1.0 / 6.0 ) * ( a * ( a * ( - a + 3.0 ) - 3.0 ) + 1.0 );\n	}\n	float w1( float a ) {\n		return ( 1.0 / 6.0 ) * ( a *  a * ( 3.0 * a - 6.0 ) + 4.0 );\n	}\n	float w2( float a ){\n		return ( 1.0 / 6.0 ) * ( a * ( a * ( - 3.0 * a + 3.0 ) + 3.0 ) + 1.0 );\n	}\n	float w3( float a ) {\n		return ( 1.0 / 6.0 ) * ( a * a * a );\n	}\n	float g0( float a ) {\n		return w0( a ) + w1( a );\n	}\n	float g1( float a ) {\n		return w2( a ) + w3( a );\n	}\n	float h0( float a ) {\n		return - 1.0 + w1( a ) / ( w0( a ) + w1( a ) );\n	}\n	float h1( float a ) {\n		return 1.0 + w3( a ) / ( w2( a ) + w3( a ) );\n	}\n	vec4 bicubic( sampler2D tex, vec2 uv, vec4 texelSize, float lod ) {\n		uv = uv * texelSize.zw + 0.5;\n		vec2 iuv = floor( uv );\n		vec2 fuv = fract( uv );\n		float g0x = g0( fuv.x );\n		float g1x = g1( fuv.x );\n		float h0x = h0( fuv.x );\n		float h1x = h1( fuv.x );\n		float h0y = h0( fuv.y );\n		float h1y = h1( fuv.y );\n		vec2 p0 = ( vec2( iuv.x + h0x, iuv.y + h0y ) - 0.5 ) * texelSize.xy;\n		vec2 p1 = ( vec2( iuv.x + h1x, iuv.y + h0y ) - 0.5 ) * texelSize.xy;\n		vec2 p2 = ( vec2( iuv.x + h0x, iuv.y + h1y ) - 0.5 ) * texelSize.xy;\n		vec2 p3 = ( vec2( iuv.x + h1x, iuv.y + h1y ) - 0.5 ) * texelSize.xy;\n		return g0( fuv.y ) * ( g0x * textureLod( tex, p0, lod ) + g1x * textureLod( tex, p1, lod ) ) +\n			g1( fuv.y ) * ( g0x * textureLod( tex, p2, lod ) + g1x * textureLod( tex, p3, lod ) );\n	}\n	vec4 textureBicubic( sampler2D sampler, vec2 uv, float lod ) {\n		vec2 fLodSize = vec2( textureSize( sampler, int( lod ) ) );\n		vec2 cLodSize = vec2( textureSize( sampler, int( lod + 1.0 ) ) );\n		vec2 fLodSizeInv = 1.0 / fLodSize;\n		vec2 cLodSizeInv = 1.0 / cLodSize;\n		vec4 fSample = bicubic( sampler, uv, vec4( fLodSizeInv, fLodSize ), floor( lod ) );\n		vec4 cSample = bicubic( sampler, uv, vec4( cLodSizeInv, cLodSize ), ceil( lod ) );\n		return mix( fSample, cSample, fract( lod ) );\n	}\n	vec3 getVolumeTransmissionRay( const in vec3 n, const in vec3 v, const in float thickness, const in float ior, const in mat4 modelMatrix ) {\n		vec3 refractionVector = refract( - v, normalize( n ), 1.0 / ior );\n		vec3 modelScale;\n		modelScale.x = length( vec3( modelMatrix[ 0 ].xyz ) );\n		modelScale.y = length( vec3( modelMatrix[ 1 ].xyz ) );\n		modelScale.z = length( vec3( modelMatrix[ 2 ].xyz ) );\n		return normalize( refractionVector ) * thickness * modelScale;\n	}\n	float applyIorToRoughness( const in float roughness, const in float ior ) {\n		return roughness * clamp( ior * 2.0 - 2.0, 0.0, 1.0 );\n	}\n	vec4 getTransmissionSample( const in vec2 fragCoord, const in float roughness, const in float ior ) {\n		float lod = log2( transmissionSamplerSize.x ) * applyIorToRoughness( roughness, ior );\n		return textureBicubic( transmissionSamplerMap, fragCoord.xy, lod );\n	}\n	vec3 volumeAttenuation( const in float transmissionDistance, const in vec3 attenuationColor, const in float attenuationDistance ) {\n		if ( isinf( attenuationDistance ) ) {\n			return vec3( 1.0 );\n		} else {\n			vec3 attenuationCoefficient = -log( attenuationColor ) / attenuationDistance;\n			vec3 transmittance = exp( - attenuationCoefficient * transmissionDistance );			return transmittance;\n		}\n	}\n	vec4 getIBLVolumeRefraction( const in vec3 n, const in vec3 v, const in float roughness, const in vec3 diffuseColor,\n		const in vec3 specularColor, const in float specularF90, const in vec3 position, const in mat4 modelMatrix,\n		const in mat4 viewMatrix, const in mat4 projMatrix, const in float ior, const in float thickness,\n		const in vec3 attenuationColor, const in float attenuationDistance ) {\n		vec3 transmissionRay = getVolumeTransmissionRay( n, v, thickness, ior, modelMatrix );\n		vec3 refractedRayExit = position + transmissionRay;\n		vec4 ndcPos = projMatrix * viewMatrix * vec4( refractedRayExit, 1.0 );\n		vec2 refractionCoords = ndcPos.xy / ndcPos.w;\n		refractionCoords += 1.0;\n		refractionCoords /= 2.0;\n		vec4 transmittedLight = getTransmissionSample( refractionCoords, roughness, ior );\n		vec3 transmittance = diffuseColor * volumeAttenuation( length( transmissionRay ), attenuationColor, attenuationDistance );\n		vec3 attenuatedColor = transmittance * transmittedLight.rgb;\n		vec3 F = EnvironmentBRDF( n, v, specularColor, specularF90, roughness );\n		float transmittanceFactor = ( transmittance.r + transmittance.g + transmittance.b ) / 3.0;\n		return vec4( ( 1.0 - F ) * attenuatedColor, 1.0 - ( 1.0 - transmittedLight.a ) * transmittanceFactor );\n	}\n#endif", uv_pars_fragment: "#if defined( USE_UV ) || defined( USE_ANISOTROPY )\n	varying vec2 vUv;\n#endif\n#ifdef USE_MAP\n	varying vec2 vMapUv;\n#endif\n#ifdef USE_ALPHAMAP\n	varying vec2 vAlphaMapUv;\n#endif\n#ifdef USE_LIGHTMAP\n	varying vec2 vLightMapUv;\n#endif\n#ifdef USE_AOMAP\n	varying vec2 vAoMapUv;\n#endif\n#ifdef USE_BUMPMAP\n	varying vec2 vBumpMapUv;\n#endif\n#ifdef USE_NORMALMAP\n	varying vec2 vNormalMapUv;\n#endif\n#ifdef USE_EMISSIVEMAP\n	varying vec2 vEmissiveMapUv;\n#endif\n#ifdef USE_METALNESSMAP\n	varying vec2 vMetalnessMapUv;\n#endif\n#ifdef USE_ROUGHNESSMAP\n	varying vec2 vRoughnessMapUv;\n#endif\n#ifdef USE_ANISOTROPYMAP\n	varying vec2 vAnisotropyMapUv;\n#endif\n#ifdef USE_CLEARCOATMAP\n	varying vec2 vClearcoatMapUv;\n#endif\n#ifdef USE_CLEARCOAT_NORMALMAP\n	varying vec2 vClearcoatNormalMapUv;\n#endif\n#ifdef USE_CLEARCOAT_ROUGHNESSMAP\n	varying vec2 vClearcoatRoughnessMapUv;\n#endif\n#ifdef USE_IRIDESCENCEMAP\n	varying vec2 vIridescenceMapUv;\n#endif\n#ifdef USE_IRIDESCENCE_THICKNESSMAP\n	varying vec2 vIridescenceThicknessMapUv;\n#endif\n#ifdef USE_SHEEN_COLORMAP\n	varying vec2 vSheenColorMapUv;\n#endif\n#ifdef USE_SHEEN_ROUGHNESSMAP\n	varying vec2 vSheenRoughnessMapUv;\n#endif\n#ifdef USE_SPECULARMAP\n	varying vec2 vSpecularMapUv;\n#endif\n#ifdef USE_SPECULAR_COLORMAP\n	varying vec2 vSpecularColorMapUv;\n#endif\n#ifdef USE_SPECULAR_INTENSITYMAP\n	varying vec2 vSpecularIntensityMapUv;\n#endif\n#ifdef USE_TRANSMISSIONMAP\n	uniform mat3 transmissionMapTransform;\n	varying vec2 vTransmissionMapUv;\n#endif\n#ifdef USE_THICKNESSMAP\n	uniform mat3 thicknessMapTransform;\n	varying vec2 vThicknessMapUv;\n#endif", uv_pars_vertex: "#if defined( USE_UV ) || defined( USE_ANISOTROPY )\n	varying vec2 vUv;\n#endif\n#ifdef USE_MAP\n	uniform mat3 mapTransform;\n	varying vec2 vMapUv;\n#endif\n#ifdef USE_ALPHAMAP\n	uniform mat3 alphaMapTransform;\n	varying vec2 vAlphaMapUv;\n#endif\n#ifdef USE_LIGHTMAP\n	uniform mat3 lightMapTransform;\n	varying vec2 vLightMapUv;\n#endif\n#ifdef USE_AOMAP\n	uniform mat3 aoMapTransform;\n	varying vec2 vAoMapUv;\n#endif\n#ifdef USE_BUMPMAP\n	uniform mat3 bumpMapTransform;\n	varying vec2 vBumpMapUv;\n#endif\n#ifdef USE_NORMALMAP\n	uniform mat3 normalMapTransform;\n	varying vec2 vNormalMapUv;\n#endif\n#ifdef USE_DISPLACEMENTMAP\n	uniform mat3 displacementMapTransform;\n	varying vec2 vDisplacementMapUv;\n#endif\n#ifdef USE_EMISSIVEMAP\n	uniform mat3 emissiveMapTransform;\n	varying vec2 vEmissiveMapUv;\n#endif\n#ifdef USE_METALNESSMAP\n	uniform mat3 metalnessMapTransform;\n	varying vec2 vMetalnessMapUv;\n#endif\n#ifdef USE_ROUGHNESSMAP\n	uniform mat3 roughnessMapTransform;\n	varying vec2 vRoughnessMapUv;\n#endif\n#ifdef USE_ANISOTROPYMAP\n	uniform mat3 anisotropyMapTransform;\n	varying vec2 vAnisotropyMapUv;\n#endif\n#ifdef USE_CLEARCOATMAP\n	uniform mat3 clearcoatMapTransform;\n	varying vec2 vClearcoatMapUv;\n#endif\n#ifdef USE_CLEARCOAT_NORMALMAP\n	uniform mat3 clearcoatNormalMapTransform;\n	varying vec2 vClearcoatNormalMapUv;\n#endif\n#ifdef USE_CLEARCOAT_ROUGHNESSMAP\n	uniform mat3 clearcoatRoughnessMapTransform;\n	varying vec2 vClearcoatRoughnessMapUv;\n#endif\n#ifdef USE_SHEEN_COLORMAP\n	uniform mat3 sheenColorMapTransform;\n	varying vec2 vSheenColorMapUv;\n#endif\n#ifdef USE_SHEEN_ROUGHNESSMAP\n	uniform mat3 sheenRoughnessMapTransform;\n	varying vec2 vSheenRoughnessMapUv;\n#endif\n#ifdef USE_IRIDESCENCEMAP\n	uniform mat3 iridescenceMapTransform;\n	varying vec2 vIridescenceMapUv;\n#endif\n#ifdef USE_IRIDESCENCE_THICKNESSMAP\n	uniform mat3 iridescenceThicknessMapTransform;\n	varying vec2 vIridescenceThicknessMapUv;\n#endif\n#ifdef USE_SPECULARMAP\n	uniform mat3 specularMapTransform;\n	varying vec2 vSpecularMapUv;\n#endif\n#ifdef USE_SPECULAR_COLORMAP\n	uniform mat3 specularColorMapTransform;\n	varying vec2 vSpecularColorMapUv;\n#endif\n#ifdef USE_SPECULAR_INTENSITYMAP\n	uniform mat3 specularIntensityMapTransform;\n	varying vec2 vSpecularIntensityMapUv;\n#endif\n#ifdef USE_TRANSMISSIONMAP\n	uniform mat3 transmissionMapTransform;\n	varying vec2 vTransmissionMapUv;\n#endif\n#ifdef USE_THICKNESSMAP\n	uniform mat3 thicknessMapTransform;\n	varying vec2 vThicknessMapUv;\n#endif", uv_vertex: "#if defined( USE_UV ) || defined( USE_ANISOTROPY )\n	vUv = vec3( uv, 1 ).xy;\n#endif\n#ifdef USE_MAP\n	vMapUv = ( mapTransform * vec3( MAP_UV, 1 ) ).xy;\n#endif\n#ifdef USE_ALPHAMAP\n	vAlphaMapUv = ( alphaMapTransform * vec3( ALPHAMAP_UV, 1 ) ).xy;\n#endif\n#ifdef USE_LIGHTMAP\n	vLightMapUv = ( lightMapTransform * vec3( LIGHTMAP_UV, 1 ) ).xy;\n#endif\n#ifdef USE_AOMAP\n	vAoMapUv = ( aoMapTransform * vec3( AOMAP_UV, 1 ) ).xy;\n#endif\n#ifdef USE_BUMPMAP\n	vBumpMapUv = ( bumpMapTransform * vec3( BUMPMAP_UV, 1 ) ).xy;\n#endif\n#ifdef USE_NORMALMAP\n	vNormalMapUv = ( normalMapTransform * vec3( NORMALMAP_UV, 1 ) ).xy;\n#endif\n#ifdef USE_DISPLACEMENTMAP\n	vDisplacementMapUv = ( displacementMapTransform * vec3( DISPLACEMENTMAP_UV, 1 ) ).xy;\n#endif\n#ifdef USE_EMISSIVEMAP\n	vEmissiveMapUv = ( emissiveMapTransform * vec3( EMISSIVEMAP_UV, 1 ) ).xy;\n#endif\n#ifdef USE_METALNESSMAP\n	vMetalnessMapUv = ( metalnessMapTransform * vec3( METALNESSMAP_UV, 1 ) ).xy;\n#endif\n#ifdef USE_ROUGHNESSMAP\n	vRoughnessMapUv = ( roughnessMapTransform * vec3( ROUGHNESSMAP_UV, 1 ) ).xy;\n#endif\n#ifdef USE_ANISOTROPYMAP\n	vAnisotropyMapUv = ( anisotropyMapTransform * vec3( ANISOTROPYMAP_UV, 1 ) ).xy;\n#endif\n#ifdef USE_CLEARCOATMAP\n	vClearcoatMapUv = ( clearcoatMapTransform * vec3( CLEARCOATMAP_UV, 1 ) ).xy;\n#endif\n#ifdef USE_CLEARCOAT_NORMALMAP\n	vClearcoatNormalMapUv = ( clearcoatNormalMapTransform * vec3( CLEARCOAT_NORMALMAP_UV, 1 ) ).xy;\n#endif\n#ifdef USE_CLEARCOAT_ROUGHNESSMAP\n	vClearcoatRoughnessMapUv = ( clearcoatRoughnessMapTransform * vec3( CLEARCOAT_ROUGHNESSMAP_UV, 1 ) ).xy;\n#endif\n#ifdef USE_IRIDESCENCEMAP\n	vIridescenceMapUv = ( iridescenceMapTransform * vec3( IRIDESCENCEMAP_UV, 1 ) ).xy;\n#endif\n#ifdef USE_IRIDESCENCE_THICKNESSMAP\n	vIridescenceThicknessMapUv = ( iridescenceThicknessMapTransform * vec3( IRIDESCENCE_THICKNESSMAP_UV, 1 ) ).xy;\n#endif\n#ifdef USE_SHEEN_COLORMAP\n	vSheenColorMapUv = ( sheenColorMapTransform * vec3( SHEEN_COLORMAP_UV, 1 ) ).xy;\n#endif\n#ifdef USE_SHEEN_ROUGHNESSMAP\n	vSheenRoughnessMapUv = ( sheenRoughnessMapTransform * vec3( SHEEN_ROUGHNESSMAP_UV, 1 ) ).xy;\n#endif\n#ifdef USE_SPECULARMAP\n	vSpecularMapUv = ( specularMapTransform * vec3( SPECULARMAP_UV, 1 ) ).xy;\n#endif\n#ifdef USE_SPECULAR_COLORMAP\n	vSpecularColorMapUv = ( specularColorMapTransform * vec3( SPECULAR_COLORMAP_UV, 1 ) ).xy;\n#endif\n#ifdef USE_SPECULAR_INTENSITYMAP\n	vSpecularIntensityMapUv = ( specularIntensityMapTransform * vec3( SPECULAR_INTENSITYMAP_UV, 1 ) ).xy;\n#endif\n#ifdef USE_TRANSMISSIONMAP\n	vTransmissionMapUv = ( transmissionMapTransform * vec3( TRANSMISSIONMAP_UV, 1 ) ).xy;\n#endif\n#ifdef USE_THICKNESSMAP\n	vThicknessMapUv = ( thicknessMapTransform * vec3( THICKNESSMAP_UV, 1 ) ).xy;\n#endif", worldpos_vertex: "#if defined( USE_ENVMAP ) || defined( DISTANCE ) || defined ( USE_SHADOWMAP ) || defined ( USE_TRANSMISSION ) || NUM_SPOT_LIGHT_COORDS > 0\n	vec4 worldPosition = vec4( transformed, 1.0 );\n	#ifdef USE_BATCHING\n		worldPosition = batchingMatrix * worldPosition;\n	#endif\n	#ifdef USE_INSTANCING\n		worldPosition = instanceMatrix * worldPosition;\n	#endif\n	worldPosition = modelMatrix * worldPosition;\n#endif", background_vert: "varying vec2 vUv;\nuniform mat3 uvTransform;\nvoid main() {\n	vUv = ( uvTransform * vec3( uv, 1 ) ).xy;\n	gl_Position = vec4( position.xy, 1.0, 1.0 );\n}", background_frag: "uniform sampler2D t2D;\nuniform float backgroundIntensity;\nvarying vec2 vUv;\nvoid main() {\n	vec4 texColor = texture2D( t2D, vUv );\n	#ifdef DECODE_VIDEO_TEXTURE\n		texColor = vec4( mix( pow( texColor.rgb * 0.9478672986 + vec3( 0.0521327014 ), vec3( 2.4 ) ), texColor.rgb * 0.0773993808, vec3( lessThanEqual( texColor.rgb, vec3( 0.04045 ) ) ) ), texColor.w );\n	#endif\n	texColor.rgb *= backgroundIntensity;\n	gl_FragColor = texColor;\n	#include <tonemapping_fragment>\n	#include <colorspace_fragment>\n}", backgroundCube_vert: "varying vec3 vWorldDirection;\n#include <common>\nvoid main() {\n	vWorldDirection = transformDirection( position, modelMatrix );\n	#include <begin_vertex>\n	#include <project_vertex>\n	gl_Position.z = gl_Position.w;\n}", backgroundCube_frag: "#ifdef ENVMAP_TYPE_CUBE\n	uniform samplerCube envMap;\n#elif defined( ENVMAP_TYPE_CUBE_UV )\n	uniform sampler2D envMap;\n#endif\nuniform float flipEnvMap;\nuniform float backgroundBlurriness;\nuniform float backgroundIntensity;\nvarying vec3 vWorldDirection;\n#include <cube_uv_reflection_fragment>\nvoid main() {\n	#ifdef ENVMAP_TYPE_CUBE\n		vec4 texColor = textureCube( envMap, vec3( flipEnvMap * vWorldDirection.x, vWorldDirection.yz ) );\n	#elif defined( ENVMAP_TYPE_CUBE_UV )\n		vec4 texColor = textureCubeUV( envMap, vWorldDirection, backgroundBlurriness );\n	#else\n		vec4 texColor = vec4( 0.0, 0.0, 0.0, 1.0 );\n	#endif\n	texColor.rgb *= backgroundIntensity;\n	gl_FragColor = texColor;\n	#include <tonemapping_fragment>\n	#include <colorspace_fragment>\n}", cube_vert: "varying vec3 vWorldDirection;\n#include <common>\nvoid main() {\n	vWorldDirection = transformDirection( position, modelMatrix );\n	#include <begin_vertex>\n	#include <project_vertex>\n	gl_Position.z = gl_Position.w;\n}", cube_frag: "uniform samplerCube tCube;\nuniform float tFlip;\nuniform float opacity;\nvarying vec3 vWorldDirection;\nvoid main() {\n	vec4 texColor = textureCube( tCube, vec3( tFlip * vWorldDirection.x, vWorldDirection.yz ) );\n	gl_FragColor = texColor;\n	gl_FragColor.a *= opacity;\n	#include <tonemapping_fragment>\n	#include <colorspace_fragment>\n}", depth_vert: "#include <common>\n#include <batching_pars_vertex>\n#include <uv_pars_vertex>\n#include <displacementmap_pars_vertex>\n#include <morphtarget_pars_vertex>\n#include <skinning_pars_vertex>\n#include <logdepthbuf_pars_vertex>\n#include <clipping_planes_pars_vertex>\nvarying vec2 vHighPrecisionZW;\nvoid main() {\n	#include <uv_vertex>\n	#include <batching_vertex>\n	#include <skinbase_vertex>\n	#ifdef USE_DISPLACEMENTMAP\n		#include <beginnormal_vertex>\n		#include <morphnormal_vertex>\n		#include <skinnormal_vertex>\n	#endif\n	#include <begin_vertex>\n	#include <morphtarget_vertex>\n	#include <skinning_vertex>\n	#include <displacementmap_vertex>\n	#include <project_vertex>\n	#include <logdepthbuf_vertex>\n	#include <clipping_planes_vertex>\n	vHighPrecisionZW = gl_Position.zw;\n}", depth_frag: "#if DEPTH_PACKING == 3200\n	uniform float opacity;\n#endif\n#include <common>\n#include <packing>\n#include <uv_pars_fragment>\n#include <map_pars_fragment>\n#include <alphamap_pars_fragment>\n#include <alphatest_pars_fragment>\n#include <alphahash_pars_fragment>\n#include <logdepthbuf_pars_fragment>\n#include <clipping_planes_pars_fragment>\nvarying vec2 vHighPrecisionZW;\nvoid main() {\n	#include <clipping_planes_fragment>\n	vec4 diffuseColor = vec4( 1.0 );\n	#if DEPTH_PACKING == 3200\n		diffuseColor.a = opacity;\n	#endif\n	#include <map_fragment>\n	#include <alphamap_fragment>\n	#include <alphatest_fragment>\n	#include <alphahash_fragment>\n	#include <logdepthbuf_fragment>\n	float fragCoordZ = 0.5 * vHighPrecisionZW[0] / vHighPrecisionZW[1] + 0.5;\n	#if DEPTH_PACKING == 3200\n		gl_FragColor = vec4( vec3( 1.0 - fragCoordZ ), opacity );\n	#elif DEPTH_PACKING == 3201\n		gl_FragColor = packDepthToRGBA( fragCoordZ );\n	#endif\n}", distanceRGBA_vert: "#define DISTANCE\nvarying vec3 vWorldPosition;\n#include <common>\n#include <batching_pars_vertex>\n#include <uv_pars_vertex>\n#include <displacementmap_pars_vertex>\n#include <morphtarget_pars_vertex>\n#include <skinning_pars_vertex>\n#include <clipping_planes_pars_vertex>\nvoid main() {\n	#include <uv_vertex>\n	#include <batching_vertex>\n	#include <skinbase_vertex>\n	#ifdef USE_DISPLACEMENTMAP\n		#include <beginnormal_vertex>\n		#include <morphnormal_vertex>\n		#include <skinnormal_vertex>\n	#endif\n	#include <begin_vertex>\n	#include <morphtarget_vertex>\n	#include <skinning_vertex>\n	#include <displacementmap_vertex>\n	#include <project_vertex>\n	#include <worldpos_vertex>\n	#include <clipping_planes_vertex>\n	vWorldPosition = worldPosition.xyz;\n}", distanceRGBA_frag: "#define DISTANCE\nuniform vec3 referencePosition;\nuniform float nearDistance;\nuniform float farDistance;\nvarying vec3 vWorldPosition;\n#include <common>\n#include <packing>\n#include <uv_pars_fragment>\n#include <map_pars_fragment>\n#include <alphamap_pars_fragment>\n#include <alphatest_pars_fragment>\n#include <alphahash_pars_fragment>\n#include <clipping_planes_pars_fragment>\nvoid main () {\n	#include <clipping_planes_fragment>\n	vec4 diffuseColor = vec4( 1.0 );\n	#include <map_fragment>\n	#include <alphamap_fragment>\n	#include <alphatest_fragment>\n	#include <alphahash_fragment>\n	float dist = length( vWorldPosition - referencePosition );\n	dist = ( dist - nearDistance ) / ( farDistance - nearDistance );\n	dist = saturate( dist );\n	gl_FragColor = packDepthToRGBA( dist );\n}", equirect_vert: "varying vec3 vWorldDirection;\n#include <common>\nvoid main() {\n	vWorldDirection = transformDirection( position, modelMatrix );\n	#include <begin_vertex>\n	#include <project_vertex>\n}", equirect_frag: "uniform sampler2D tEquirect;\nvarying vec3 vWorldDirection;\n#include <common>\nvoid main() {\n	vec3 direction = normalize( vWorldDirection );\n	vec2 sampleUV = equirectUv( direction );\n	gl_FragColor = texture2D( tEquirect, sampleUV );\n	#include <tonemapping_fragment>\n	#include <colorspace_fragment>\n}", linedashed_vert: "uniform float scale;\nattribute float lineDistance;\nvarying float vLineDistance;\n#include <common>\n#include <uv_pars_vertex>\n#include <color_pars_vertex>\n#include <fog_pars_vertex>\n#include <morphtarget_pars_vertex>\n#include <logdepthbuf_pars_vertex>\n#include <clipping_planes_pars_vertex>\nvoid main() {\n	vLineDistance = scale * lineDistance;\n	#include <uv_vertex>\n	#include <color_vertex>\n	#include <morphcolor_vertex>\n	#include <begin_vertex>\n	#include <morphtarget_vertex>\n	#include <project_vertex>\n	#include <logdepthbuf_vertex>\n	#include <clipping_planes_vertex>\n	#include <fog_vertex>\n}", linedashed_frag: "uniform vec3 diffuse;\nuniform float opacity;\nuniform float dashSize;\nuniform float totalSize;\nvarying float vLineDistance;\n#include <common>\n#include <color_pars_fragment>\n#include <uv_pars_fragment>\n#include <map_pars_fragment>\n#include <fog_pars_fragment>\n#include <logdepthbuf_pars_fragment>\n#include <clipping_planes_pars_fragment>\nvoid main() {\n	#include <clipping_planes_fragment>\n	if ( mod( vLineDistance, totalSize ) > dashSize ) {\n		discard;\n	}\n	vec3 outgoingLight = vec3( 0.0 );\n	vec4 diffuseColor = vec4( diffuse, opacity );\n	#include <logdepthbuf_fragment>\n	#include <map_fragment>\n	#include <color_fragment>\n	outgoingLight = diffuseColor.rgb;\n	#include <opaque_fragment>\n	#include <tonemapping_fragment>\n	#include <colorspace_fragment>\n	#include <fog_fragment>\n	#include <premultiplied_alpha_fragment>\n}", meshbasic_vert: "#include <common>\n#include <batching_pars_vertex>\n#include <uv_pars_vertex>\n#include <envmap_pars_vertex>\n#include <color_pars_vertex>\n#include <fog_pars_vertex>\n#include <morphtarget_pars_vertex>\n#include <skinning_pars_vertex>\n#include <logdepthbuf_pars_vertex>\n#include <clipping_planes_pars_vertex>\nvoid main() {\n	#include <uv_vertex>\n	#include <color_vertex>\n	#include <morphcolor_vertex>\n	#include <batching_vertex>\n	#if defined ( USE_ENVMAP ) || defined ( USE_SKINNING )\n		#include <beginnormal_vertex>\n		#include <morphnormal_vertex>\n		#include <skinbase_vertex>\n		#include <skinnormal_vertex>\n		#include <defaultnormal_vertex>\n	#endif\n	#include <begin_vertex>\n	#include <morphtarget_vertex>\n	#include <skinning_vertex>\n	#include <project_vertex>\n	#include <logdepthbuf_vertex>\n	#include <clipping_planes_vertex>\n	#include <worldpos_vertex>\n	#include <envmap_vertex>\n	#include <fog_vertex>\n}", meshbasic_frag: "uniform vec3 diffuse;\nuniform float opacity;\n#ifndef FLAT_SHADED\n	varying vec3 vNormal;\n#endif\n#include <common>\n#include <dithering_pars_fragment>\n#include <color_pars_fragment>\n#include <uv_pars_fragment>\n#include <map_pars_fragment>\n#include <alphamap_pars_fragment>\n#include <alphatest_pars_fragment>\n#include <alphahash_pars_fragment>\n#include <aomap_pars_fragment>\n#include <lightmap_pars_fragment>\n#include <envmap_common_pars_fragment>\n#include <envmap_pars_fragment>\n#include <fog_pars_fragment>\n#include <specularmap_pars_fragment>\n#include <logdepthbuf_pars_fragment>\n#include <clipping_planes_pars_fragment>\nvoid main() {\n	#include <clipping_planes_fragment>\n	vec4 diffuseColor = vec4( diffuse, opacity );\n	#include <logdepthbuf_fragment>\n	#include <map_fragment>\n	#include <color_fragment>\n	#include <alphamap_fragment>\n	#include <alphatest_fragment>\n	#include <alphahash_fragment>\n	#include <specularmap_fragment>\n	ReflectedLight reflectedLight = ReflectedLight( vec3( 0.0 ), vec3( 0.0 ), vec3( 0.0 ), vec3( 0.0 ) );\n	#ifdef USE_LIGHTMAP\n		vec4 lightMapTexel = texture2D( lightMap, vLightMapUv );\n		reflectedLight.indirectDiffuse += lightMapTexel.rgb * lightMapIntensity * RECIPROCAL_PI;\n	#else\n		reflectedLight.indirectDiffuse += vec3( 1.0 );\n	#endif\n	#include <aomap_fragment>\n	reflectedLight.indirectDiffuse *= diffuseColor.rgb;\n	vec3 outgoingLight = reflectedLight.indirectDiffuse;\n	#include <envmap_fragment>\n	#include <opaque_fragment>\n	#include <tonemapping_fragment>\n	#include <colorspace_fragment>\n	#include <fog_fragment>\n	#include <premultiplied_alpha_fragment>\n	#include <dithering_fragment>\n}", meshlambert_vert: "#define LAMBERT\nvarying vec3 vViewPosition;\n#include <common>\n#include <batching_pars_vertex>\n#include <uv_pars_vertex>\n#include <displacementmap_pars_vertex>\n#include <envmap_pars_vertex>\n#include <color_pars_vertex>\n#include <fog_pars_vertex>\n#include <normal_pars_vertex>\n#include <morphtarget_pars_vertex>\n#include <skinning_pars_vertex>\n#include <shadowmap_pars_vertex>\n#include <logdepthbuf_pars_vertex>\n#include <clipping_planes_pars_vertex>\nvoid main() {\n	#include <uv_vertex>\n	#include <color_vertex>\n	#include <morphcolor_vertex>\n	#include <batching_vertex>\n	#include <beginnormal_vertex>\n	#include <morphnormal_vertex>\n	#include <skinbase_vertex>\n	#include <skinnormal_vertex>\n	#include <defaultnormal_vertex>\n	#include <normal_vertex>\n	#include <begin_vertex>\n	#include <morphtarget_vertex>\n	#include <skinning_vertex>\n	#include <displacementmap_vertex>\n	#include <project_vertex>\n	#include <logdepthbuf_vertex>\n	#include <clipping_planes_vertex>\n	vViewPosition = - mvPosition.xyz;\n	#include <worldpos_vertex>\n	#include <envmap_vertex>\n	#include <shadowmap_vertex>\n	#include <fog_vertex>\n}", meshlambert_frag: "#define LAMBERT\nuniform vec3 diffuse;\nuniform vec3 emissive;\nuniform float opacity;\n#include <common>\n#include <packing>\n#include <dithering_pars_fragment>\n#include <color_pars_fragment>\n#include <uv_pars_fragment>\n#include <map_pars_fragment>\n#include <alphamap_pars_fragment>\n#include <alphatest_pars_fragment>\n#include <alphahash_pars_fragment>\n#include <aomap_pars_fragment>\n#include <lightmap_pars_fragment>\n#include <emissivemap_pars_fragment>\n#include <envmap_common_pars_fragment>\n#include <envmap_pars_fragment>\n#include <fog_pars_fragment>\n#include <bsdfs>\n#include <lights_pars_begin>\n#include <normal_pars_fragment>\n#include <lights_lambert_pars_fragment>\n#include <shadowmap_pars_fragment>\n#include <bumpmap_pars_fragment>\n#include <normalmap_pars_fragment>\n#include <specularmap_pars_fragment>\n#include <logdepthbuf_pars_fragment>\n#include <clipping_planes_pars_fragment>\nvoid main() {\n	#include <clipping_planes_fragment>\n	vec4 diffuseColor = vec4( diffuse, opacity );\n	ReflectedLight reflectedLight = ReflectedLight( vec3( 0.0 ), vec3( 0.0 ), vec3( 0.0 ), vec3( 0.0 ) );\n	vec3 totalEmissiveRadiance = emissive;\n	#include <logdepthbuf_fragment>\n	#include <map_fragment>\n	#include <color_fragment>\n	#include <alphamap_fragment>\n	#include <alphatest_fragment>\n	#include <alphahash_fragment>\n	#include <specularmap_fragment>\n	#include <normal_fragment_begin>\n	#include <normal_fragment_maps>\n	#include <emissivemap_fragment>\n	#include <lights_lambert_fragment>\n	#include <lights_fragment_begin>\n	#include <lights_fragment_maps>\n	#include <lights_fragment_end>\n	#include <aomap_fragment>\n	vec3 outgoingLight = reflectedLight.directDiffuse + reflectedLight.indirectDiffuse + totalEmissiveRadiance;\n	#include <envmap_fragment>\n	#include <opaque_fragment>\n	#include <tonemapping_fragment>\n	#include <colorspace_fragment>\n	#include <fog_fragment>\n	#include <premultiplied_alpha_fragment>\n	#include <dithering_fragment>\n}", meshmatcap_vert: "#define MATCAP\nvarying vec3 vViewPosition;\n#include <common>\n#include <batching_pars_vertex>\n#include <uv_pars_vertex>\n#include <color_pars_vertex>\n#include <displacementmap_pars_vertex>\n#include <fog_pars_vertex>\n#include <normal_pars_vertex>\n#include <morphtarget_pars_vertex>\n#include <skinning_pars_vertex>\n#include <logdepthbuf_pars_vertex>\n#include <clipping_planes_pars_vertex>\nvoid main() {\n	#include <uv_vertex>\n	#include <color_vertex>\n	#include <morphcolor_vertex>\n	#include <batching_vertex>\n	#include <beginnormal_vertex>\n	#include <morphnormal_vertex>\n	#include <skinbase_vertex>\n	#include <skinnormal_vertex>\n	#include <defaultnormal_vertex>\n	#include <normal_vertex>\n	#include <begin_vertex>\n	#include <morphtarget_vertex>\n	#include <skinning_vertex>\n	#include <displacementmap_vertex>\n	#include <project_vertex>\n	#include <logdepthbuf_vertex>\n	#include <clipping_planes_vertex>\n	#include <fog_vertex>\n	vViewPosition = - mvPosition.xyz;\n}", meshmatcap_frag: "#define MATCAP\nuniform vec3 diffuse;\nuniform float opacity;\nuniform sampler2D matcap;\nvarying vec3 vViewPosition;\n#include <common>\n#include <dithering_pars_fragment>\n#include <color_pars_fragment>\n#include <uv_pars_fragment>\n#include <map_pars_fragment>\n#include <alphamap_pars_fragment>\n#include <alphatest_pars_fragment>\n#include <alphahash_pars_fragment>\n#include <fog_pars_fragment>\n#include <normal_pars_fragment>\n#include <bumpmap_pars_fragment>\n#include <normalmap_pars_fragment>\n#include <logdepthbuf_pars_fragment>\n#include <clipping_planes_pars_fragment>\nvoid main() {\n	#include <clipping_planes_fragment>\n	vec4 diffuseColor = vec4( diffuse, opacity );\n	#include <logdepthbuf_fragment>\n	#include <map_fragment>\n	#include <color_fragment>\n	#include <alphamap_fragment>\n	#include <alphatest_fragment>\n	#include <alphahash_fragment>\n	#include <normal_fragment_begin>\n	#include <normal_fragment_maps>\n	vec3 viewDir = normalize( vViewPosition );\n	vec3 x = normalize( vec3( viewDir.z, 0.0, - viewDir.x ) );\n	vec3 y = cross( viewDir, x );\n	vec2 uv = vec2( dot( x, normal ), dot( y, normal ) ) * 0.495 + 0.5;\n	#ifdef USE_MATCAP\n		vec4 matcapColor = texture2D( matcap, uv );\n	#else\n		vec4 matcapColor = vec4( vec3( mix( 0.2, 0.8, uv.y ) ), 1.0 );\n	#endif\n	vec3 outgoingLight = diffuseColor.rgb * matcapColor.rgb;\n	#include <opaque_fragment>\n	#include <tonemapping_fragment>\n	#include <colorspace_fragment>\n	#include <fog_fragment>\n	#include <premultiplied_alpha_fragment>\n	#include <dithering_fragment>\n}", meshnormal_vert: "#define NORMAL\n#if defined( FLAT_SHADED ) || defined( USE_BUMPMAP ) || defined( USE_NORMALMAP_TANGENTSPACE )\n	varying vec3 vViewPosition;\n#endif\n#include <common>\n#include <batching_pars_vertex>\n#include <uv_pars_vertex>\n#include <displacementmap_pars_vertex>\n#include <normal_pars_vertex>\n#include <morphtarget_pars_vertex>\n#include <skinning_pars_vertex>\n#include <logdepthbuf_pars_vertex>\n#include <clipping_planes_pars_vertex>\nvoid main() {\n	#include <uv_vertex>\n	#include <batching_vertex>\n	#include <beginnormal_vertex>\n	#include <morphnormal_vertex>\n	#include <skinbase_vertex>\n	#include <skinnormal_vertex>\n	#include <defaultnormal_vertex>\n	#include <normal_vertex>\n	#include <begin_vertex>\n	#include <morphtarget_vertex>\n	#include <skinning_vertex>\n	#include <displacementmap_vertex>\n	#include <project_vertex>\n	#include <logdepthbuf_vertex>\n	#include <clipping_planes_vertex>\n#if defined( FLAT_SHADED ) || defined( USE_BUMPMAP ) || defined( USE_NORMALMAP_TANGENTSPACE )\n	vViewPosition = - mvPosition.xyz;\n#endif\n}", meshnormal_frag: "#define NORMAL\nuniform float opacity;\n#if defined( FLAT_SHADED ) || defined( USE_BUMPMAP ) || defined( USE_NORMALMAP_TANGENTSPACE )\n	varying vec3 vViewPosition;\n#endif\n#include <packing>\n#include <uv_pars_fragment>\n#include <normal_pars_fragment>\n#include <bumpmap_pars_fragment>\n#include <normalmap_pars_fragment>\n#include <logdepthbuf_pars_fragment>\n#include <clipping_planes_pars_fragment>\nvoid main() {\n	#include <clipping_planes_fragment>\n	#include <logdepthbuf_fragment>\n	#include <normal_fragment_begin>\n	#include <normal_fragment_maps>\n	gl_FragColor = vec4( packNormalToRGB( normal ), opacity );\n	#ifdef OPAQUE\n		gl_FragColor.a = 1.0;\n	#endif\n}", meshphong_vert: "#define PHONG\nvarying vec3 vViewPosition;\n#include <common>\n#include <batching_pars_vertex>\n#include <uv_pars_vertex>\n#include <displacementmap_pars_vertex>\n#include <envmap_pars_vertex>\n#include <color_pars_vertex>\n#include <fog_pars_vertex>\n#include <normal_pars_vertex>\n#include <morphtarget_pars_vertex>\n#include <skinning_pars_vertex>\n#include <shadowmap_pars_vertex>\n#include <logdepthbuf_pars_vertex>\n#include <clipping_planes_pars_vertex>\nvoid main() {\n	#include <uv_vertex>\n	#include <color_vertex>\n	#include <morphcolor_vertex>\n	#include <batching_vertex>\n	#include <beginnormal_vertex>\n	#include <morphnormal_vertex>\n	#include <skinbase_vertex>\n	#include <skinnormal_vertex>\n	#include <defaultnormal_vertex>\n	#include <normal_vertex>\n	#include <begin_vertex>\n	#include <morphtarget_vertex>\n	#include <skinning_vertex>\n	#include <displacementmap_vertex>\n	#include <project_vertex>\n	#include <logdepthbuf_vertex>\n	#include <clipping_planes_vertex>\n	vViewPosition = - mvPosition.xyz;\n	#include <worldpos_vertex>\n	#include <envmap_vertex>\n	#include <shadowmap_vertex>\n	#include <fog_vertex>\n}", meshphong_frag: "#define PHONG\nuniform vec3 diffuse;\nuniform vec3 emissive;\nuniform vec3 specular;\nuniform float shininess;\nuniform float opacity;\n#include <common>\n#include <packing>\n#include <dithering_pars_fragment>\n#include <color_pars_fragment>\n#include <uv_pars_fragment>\n#include <map_pars_fragment>\n#include <alphamap_pars_fragment>\n#include <alphatest_pars_fragment>\n#include <alphahash_pars_fragment>\n#include <aomap_pars_fragment>\n#include <lightmap_pars_fragment>\n#include <emissivemap_pars_fragment>\n#include <envmap_common_pars_fragment>\n#include <envmap_pars_fragment>\n#include <fog_pars_fragment>\n#include <bsdfs>\n#include <lights_pars_begin>\n#include <normal_pars_fragment>\n#include <lights_phong_pars_fragment>\n#include <shadowmap_pars_fragment>\n#include <bumpmap_pars_fragment>\n#include <normalmap_pars_fragment>\n#include <specularmap_pars_fragment>\n#include <logdepthbuf_pars_fragment>\n#include <clipping_planes_pars_fragment>\nvoid main() {\n	#include <clipping_planes_fragment>\n	vec4 diffuseColor = vec4( diffuse, opacity );\n	ReflectedLight reflectedLight = ReflectedLight( vec3( 0.0 ), vec3( 0.0 ), vec3( 0.0 ), vec3( 0.0 ) );\n	vec3 totalEmissiveRadiance = emissive;\n	#include <logdepthbuf_fragment>\n	#include <map_fragment>\n	#include <color_fragment>\n	#include <alphamap_fragment>\n	#include <alphatest_fragment>\n	#include <alphahash_fragment>\n	#include <specularmap_fragment>\n	#include <normal_fragment_begin>\n	#include <normal_fragment_maps>\n	#include <emissivemap_fragment>\n	#include <lights_phong_fragment>\n	#include <lights_fragment_begin>\n	#include <lights_fragment_maps>\n	#include <lights_fragment_end>\n	#include <aomap_fragment>\n	vec3 outgoingLight = reflectedLight.directDiffuse + reflectedLight.indirectDiffuse + reflectedLight.directSpecular + reflectedLight.indirectSpecular + totalEmissiveRadiance;\n	#include <envmap_fragment>\n	#include <opaque_fragment>\n	#include <tonemapping_fragment>\n	#include <colorspace_fragment>\n	#include <fog_fragment>\n	#include <premultiplied_alpha_fragment>\n	#include <dithering_fragment>\n}", meshphysical_vert: "#define STANDARD\nvarying vec3 vViewPosition;\n#ifdef USE_TRANSMISSION\n	varying vec3 vWorldPosition;\n#endif\n#include <common>\n#include <batching_pars_vertex>\n#include <uv_pars_vertex>\n#include <displacementmap_pars_vertex>\n#include <color_pars_vertex>\n#include <fog_pars_vertex>\n#include <normal_pars_vertex>\n#include <morphtarget_pars_vertex>\n#include <skinning_pars_vertex>\n#include <shadowmap_pars_vertex>\n#include <logdepthbuf_pars_vertex>\n#include <clipping_planes_pars_vertex>\nvoid main() {\n	#include <uv_vertex>\n	#include <color_vertex>\n	#include <morphcolor_vertex>\n	#include <batching_vertex>\n	#include <beginnormal_vertex>\n	#include <morphnormal_vertex>\n	#include <skinbase_vertex>\n	#include <skinnormal_vertex>\n	#include <defaultnormal_vertex>\n	#include <normal_vertex>\n	#include <begin_vertex>\n	#include <morphtarget_vertex>\n	#include <skinning_vertex>\n	#include <displacementmap_vertex>\n	#include <project_vertex>\n	#include <logdepthbuf_vertex>\n	#include <clipping_planes_vertex>\n	vViewPosition = - mvPosition.xyz;\n	#include <worldpos_vertex>\n	#include <shadowmap_vertex>\n	#include <fog_vertex>\n#ifdef USE_TRANSMISSION\n	vWorldPosition = worldPosition.xyz;\n#endif\n}", meshphysical_frag: "#define STANDARD\n#ifdef PHYSICAL\n	#define IOR\n	#define USE_SPECULAR\n#endif\nuniform vec3 diffuse;\nuniform vec3 emissive;\nuniform float roughness;\nuniform float metalness;\nuniform float opacity;\n#ifdef IOR\n	uniform float ior;\n#endif\n#ifdef USE_SPECULAR\n	uniform float specularIntensity;\n	uniform vec3 specularColor;\n	#ifdef USE_SPECULAR_COLORMAP\n		uniform sampler2D specularColorMap;\n	#endif\n	#ifdef USE_SPECULAR_INTENSITYMAP\n		uniform sampler2D specularIntensityMap;\n	#endif\n#endif\n#ifdef USE_CLEARCOAT\n	uniform float clearcoat;\n	uniform float clearcoatRoughness;\n#endif\n#ifdef USE_IRIDESCENCE\n	uniform float iridescence;\n	uniform float iridescenceIOR;\n	uniform float iridescenceThicknessMinimum;\n	uniform float iridescenceThicknessMaximum;\n#endif\n#ifdef USE_SHEEN\n	uniform vec3 sheenColor;\n	uniform float sheenRoughness;\n	#ifdef USE_SHEEN_COLORMAP\n		uniform sampler2D sheenColorMap;\n	#endif\n	#ifdef USE_SHEEN_ROUGHNESSMAP\n		uniform sampler2D sheenRoughnessMap;\n	#endif\n#endif\n#ifdef USE_ANISOTROPY\n	uniform vec2 anisotropyVector;\n	#ifdef USE_ANISOTROPYMAP\n		uniform sampler2D anisotropyMap;\n	#endif\n#endif\nvarying vec3 vViewPosition;\n#include <common>\n#include <packing>\n#include <dithering_pars_fragment>\n#include <color_pars_fragment>\n#include <uv_pars_fragment>\n#include <map_pars_fragment>\n#include <alphamap_pars_fragment>\n#include <alphatest_pars_fragment>\n#include <alphahash_pars_fragment>\n#include <aomap_pars_fragment>\n#include <lightmap_pars_fragment>\n#include <emissivemap_pars_fragment>\n#include <iridescence_fragment>\n#include <cube_uv_reflection_fragment>\n#include <envmap_common_pars_fragment>\n#include <envmap_physical_pars_fragment>\n#include <fog_pars_fragment>\n#include <lights_pars_begin>\n#include <normal_pars_fragment>\n#include <lights_physical_pars_fragment>\n#include <transmission_pars_fragment>\n#include <shadowmap_pars_fragment>\n#include <bumpmap_pars_fragment>\n#include <normalmap_pars_fragment>\n#include <clearcoat_pars_fragment>\n#include <iridescence_pars_fragment>\n#include <roughnessmap_pars_fragment>\n#include <metalnessmap_pars_fragment>\n#include <logdepthbuf_pars_fragment>\n#include <clipping_planes_pars_fragment>\nvoid main() {\n	#include <clipping_planes_fragment>\n	vec4 diffuseColor = vec4( diffuse, opacity );\n	ReflectedLight reflectedLight = ReflectedLight( vec3( 0.0 ), vec3( 0.0 ), vec3( 0.0 ), vec3( 0.0 ) );\n	vec3 totalEmissiveRadiance = emissive;\n	#include <logdepthbuf_fragment>\n	#include <map_fragment>\n	#include <color_fragment>\n	#include <alphamap_fragment>\n	#include <alphatest_fragment>\n	#include <alphahash_fragment>\n	#include <roughnessmap_fragment>\n	#include <metalnessmap_fragment>\n	#include <normal_fragment_begin>\n	#include <normal_fragment_maps>\n	#include <clearcoat_normal_fragment_begin>\n	#include <clearcoat_normal_fragment_maps>\n	#include <emissivemap_fragment>\n	#include <lights_physical_fragment>\n	#include <lights_fragment_begin>\n	#include <lights_fragment_maps>\n	#include <lights_fragment_end>\n	#include <aomap_fragment>\n	vec3 totalDiffuse = reflectedLight.directDiffuse + reflectedLight.indirectDiffuse;\n	vec3 totalSpecular = reflectedLight.directSpecular + reflectedLight.indirectSpecular;\n	#include <transmission_fragment>\n	vec3 outgoingLight = totalDiffuse + totalSpecular + totalEmissiveRadiance;\n	#ifdef USE_SHEEN\n		float sheenEnergyComp = 1.0 - 0.157 * max3( material.sheenColor );\n		outgoingLight = outgoingLight * sheenEnergyComp + sheenSpecularDirect + sheenSpecularIndirect;\n	#endif\n	#ifdef USE_CLEARCOAT\n		float dotNVcc = saturate( dot( geometryClearcoatNormal, geometryViewDir ) );\n		vec3 Fcc = F_Schlick( material.clearcoatF0, material.clearcoatF90, dotNVcc );\n		outgoingLight = outgoingLight * ( 1.0 - material.clearcoat * Fcc ) + ( clearcoatSpecularDirect + clearcoatSpecularIndirect ) * material.clearcoat;\n	#endif\n	#include <opaque_fragment>\n	#include <tonemapping_fragment>\n	#include <colorspace_fragment>\n	#include <fog_fragment>\n	#include <premultiplied_alpha_fragment>\n	#include <dithering_fragment>\n}", meshtoon_vert: "#define TOON\nvarying vec3 vViewPosition;\n#include <common>\n#include <batching_pars_vertex>\n#include <uv_pars_vertex>\n#include <displacementmap_pars_vertex>\n#include <color_pars_vertex>\n#include <fog_pars_vertex>\n#include <normal_pars_vertex>\n#include <morphtarget_pars_vertex>\n#include <skinning_pars_vertex>\n#include <shadowmap_pars_vertex>\n#include <logdepthbuf_pars_vertex>\n#include <clipping_planes_pars_vertex>\nvoid main() {\n	#include <uv_vertex>\n	#include <color_vertex>\n	#include <morphcolor_vertex>\n	#include <batching_vertex>\n	#include <beginnormal_vertex>\n	#include <morphnormal_vertex>\n	#include <skinbase_vertex>\n	#include <skinnormal_vertex>\n	#include <defaultnormal_vertex>\n	#include <normal_vertex>\n	#include <begin_vertex>\n	#include <morphtarget_vertex>\n	#include <skinning_vertex>\n	#include <displacementmap_vertex>\n	#include <project_vertex>\n	#include <logdepthbuf_vertex>\n	#include <clipping_planes_vertex>\n	vViewPosition = - mvPosition.xyz;\n	#include <worldpos_vertex>\n	#include <shadowmap_vertex>\n	#include <fog_vertex>\n}", meshtoon_frag: "#define TOON\nuniform vec3 diffuse;\nuniform vec3 emissive;\nuniform float opacity;\n#include <common>\n#include <packing>\n#include <dithering_pars_fragment>\n#include <color_pars_fragment>\n#include <uv_pars_fragment>\n#include <map_pars_fragment>\n#include <alphamap_pars_fragment>\n#include <alphatest_pars_fragment>\n#include <alphahash_pars_fragment>\n#include <aomap_pars_fragment>\n#include <lightmap_pars_fragment>\n#include <emissivemap_pars_fragment>\n#include <gradientmap_pars_fragment>\n#include <fog_pars_fragment>\n#include <bsdfs>\n#include <lights_pars_begin>\n#include <normal_pars_fragment>\n#include <lights_toon_pars_fragment>\n#include <shadowmap_pars_fragment>\n#include <bumpmap_pars_fragment>\n#include <normalmap_pars_fragment>\n#include <logdepthbuf_pars_fragment>\n#include <clipping_planes_pars_fragment>\nvoid main() {\n	#include <clipping_planes_fragment>\n	vec4 diffuseColor = vec4( diffuse, opacity );\n	ReflectedLight reflectedLight = ReflectedLight( vec3( 0.0 ), vec3( 0.0 ), vec3( 0.0 ), vec3( 0.0 ) );\n	vec3 totalEmissiveRadiance = emissive;\n	#include <logdepthbuf_fragment>\n	#include <map_fragment>\n	#include <color_fragment>\n	#include <alphamap_fragment>\n	#include <alphatest_fragment>\n	#include <alphahash_fragment>\n	#include <normal_fragment_begin>\n	#include <normal_fragment_maps>\n	#include <emissivemap_fragment>\n	#include <lights_toon_fragment>\n	#include <lights_fragment_begin>\n	#include <lights_fragment_maps>\n	#include <lights_fragment_end>\n	#include <aomap_fragment>\n	vec3 outgoingLight = reflectedLight.directDiffuse + reflectedLight.indirectDiffuse + totalEmissiveRadiance;\n	#include <opaque_fragment>\n	#include <tonemapping_fragment>\n	#include <colorspace_fragment>\n	#include <fog_fragment>\n	#include <premultiplied_alpha_fragment>\n	#include <dithering_fragment>\n}", points_vert: "uniform float size;\nuniform float scale;\n#include <common>\n#include <color_pars_vertex>\n#include <fog_pars_vertex>\n#include <morphtarget_pars_vertex>\n#include <logdepthbuf_pars_vertex>\n#include <clipping_planes_pars_vertex>\n#ifdef USE_POINTS_UV\n	varying vec2 vUv;\n	uniform mat3 uvTransform;\n#endif\nvoid main() {\n	#ifdef USE_POINTS_UV\n		vUv = ( uvTransform * vec3( uv, 1 ) ).xy;\n	#endif\n	#include <color_vertex>\n	#include <morphcolor_vertex>\n	#include <begin_vertex>\n	#include <morphtarget_vertex>\n	#include <project_vertex>\n	gl_PointSize = size;\n	#ifdef USE_SIZEATTENUATION\n		bool isPerspective = isPerspectiveMatrix( projectionMatrix );\n		if ( isPerspective ) gl_PointSize *= ( scale / - mvPosition.z );\n	#endif\n	#include <logdepthbuf_vertex>\n	#include <clipping_planes_vertex>\n	#include <worldpos_vertex>\n	#include <fog_vertex>\n}", points_frag: "uniform vec3 diffuse;\nuniform float opacity;\n#include <common>\n#include <color_pars_fragment>\n#include <map_particle_pars_fragment>\n#include <alphatest_pars_fragment>\n#include <alphahash_pars_fragment>\n#include <fog_pars_fragment>\n#include <logdepthbuf_pars_fragment>\n#include <clipping_planes_pars_fragment>\nvoid main() {\n	#include <clipping_planes_fragment>\n	vec3 outgoingLight = vec3( 0.0 );\n	vec4 diffuseColor = vec4( diffuse, opacity );\n	#include <logdepthbuf_fragment>\n	#include <map_particle_fragment>\n	#include <color_fragment>\n	#include <alphatest_fragment>\n	#include <alphahash_fragment>\n	outgoingLight = diffuseColor.rgb;\n	#include <opaque_fragment>\n	#include <tonemapping_fragment>\n	#include <colorspace_fragment>\n	#include <fog_fragment>\n	#include <premultiplied_alpha_fragment>\n}", shadow_vert: "#include <common>\n#include <batching_pars_vertex>\n#include <fog_pars_vertex>\n#include <morphtarget_pars_vertex>\n#include <skinning_pars_vertex>\n#include <logdepthbuf_pars_vertex>\n#include <shadowmap_pars_vertex>\nvoid main() {\n	#include <batching_vertex>\n	#include <beginnormal_vertex>\n	#include <morphnormal_vertex>\n	#include <skinbase_vertex>\n	#include <skinnormal_vertex>\n	#include <defaultnormal_vertex>\n	#include <begin_vertex>\n	#include <morphtarget_vertex>\n	#include <skinning_vertex>\n	#include <project_vertex>\n	#include <logdepthbuf_vertex>\n	#include <worldpos_vertex>\n	#include <shadowmap_vertex>\n	#include <fog_vertex>\n}", shadow_frag: "uniform vec3 color;\nuniform float opacity;\n#include <common>\n#include <packing>\n#include <fog_pars_fragment>\n#include <bsdfs>\n#include <lights_pars_begin>\n#include <logdepthbuf_pars_fragment>\n#include <shadowmap_pars_fragment>\n#include <shadowmask_pars_fragment>\nvoid main() {\n	#include <logdepthbuf_fragment>\n	gl_FragColor = vec4( color, opacity * ( 1.0 - getShadowMask() ) );\n	#include <tonemapping_fragment>\n	#include <colorspace_fragment>\n	#include <fog_fragment>\n}", sprite_vert: "uniform float rotation;\nuniform vec2 center;\n#include <common>\n#include <uv_pars_vertex>\n#include <fog_pars_vertex>\n#include <logdepthbuf_pars_vertex>\n#include <clipping_planes_pars_vertex>\nvoid main() {\n	#include <uv_vertex>\n	vec4 mvPosition = modelViewMatrix * vec4( 0.0, 0.0, 0.0, 1.0 );\n	vec2 scale;\n	scale.x = length( vec3( modelMatrix[ 0 ].x, modelMatrix[ 0 ].y, modelMatrix[ 0 ].z ) );\n	scale.y = length( vec3( modelMatrix[ 1 ].x, modelMatrix[ 1 ].y, modelMatrix[ 1 ].z ) );\n	#ifndef USE_SIZEATTENUATION\n		bool isPerspective = isPerspectiveMatrix( projectionMatrix );\n		if ( isPerspective ) scale *= - mvPosition.z;\n	#endif\n	vec2 alignedPosition = ( position.xy - ( center - vec2( 0.5 ) ) ) * scale;\n	vec2 rotatedPosition;\n	rotatedPosition.x = cos( rotation ) * alignedPosition.x - sin( rotation ) * alignedPosition.y;\n	rotatedPosition.y = sin( rotation ) * alignedPosition.x + cos( rotation ) * alignedPosition.y;\n	mvPosition.xy += rotatedPosition;\n	gl_Position = projectionMatrix * mvPosition;\n	#include <logdepthbuf_vertex>\n	#include <clipping_planes_vertex>\n	#include <fog_vertex>\n}", sprite_frag: "uniform vec3 diffuse;\nuniform float opacity;\n#include <common>\n#include <uv_pars_fragment>\n#include <map_pars_fragment>\n#include <alphamap_pars_fragment>\n#include <alphatest_pars_fragment>\n#include <alphahash_pars_fragment>\n#include <fog_pars_fragment>\n#include <logdepthbuf_pars_fragment>\n#include <clipping_planes_pars_fragment>\nvoid main() {\n	#include <clipping_planes_fragment>\n	vec3 outgoingLight = vec3( 0.0 );\n	vec4 diffuseColor = vec4( diffuse, opacity );\n	#include <logdepthbuf_fragment>\n	#include <map_fragment>\n	#include <alphamap_fragment>\n	#include <alphatest_fragment>\n	#include <alphahash_fragment>\n	outgoingLight = diffuseColor.rgb;\n	#include <opaque_fragment>\n	#include <tonemapping_fragment>\n	#include <colorspace_fragment>\n	#include <fog_fragment>\n}" };
  var ga = { common: { diffuse: { value: new Kr(16777215) }, opacity: { value: 1 }, map: { value: null }, mapTransform: { value: new ei() }, alphaMap: { value: null }, alphaMapTransform: { value: new ei() }, alphaTest: { value: 0 } }, specularmap: { specularMap: { value: null }, specularMapTransform: { value: new ei() } }, envmap: { envMap: { value: null }, flipEnvMap: { value: -1 }, reflectivity: { value: 1 }, ior: { value: 1.5 }, refractionRatio: { value: 0.98 } }, aomap: { aoMap: { value: null }, aoMapIntensity: { value: 1 }, aoMapTransform: { value: new ei() } }, lightmap: { lightMap: { value: null }, lightMapIntensity: { value: 1 }, lightMapTransform: { value: new ei() } }, bumpmap: { bumpMap: { value: null }, bumpMapTransform: { value: new ei() }, bumpScale: { value: 1 } }, normalmap: { normalMap: { value: null }, normalMapTransform: { value: new ei() }, normalScale: { value: new ti(1, 1) } }, displacementmap: { displacementMap: { value: null }, displacementMapTransform: { value: new ei() }, displacementScale: { value: 1 }, displacementBias: { value: 0 } }, emissivemap: { emissiveMap: { value: null }, emissiveMapTransform: { value: new ei() } }, metalnessmap: { metalnessMap: { value: null }, metalnessMapTransform: { value: new ei() } }, roughnessmap: { roughnessMap: { value: null }, roughnessMapTransform: { value: new ei() } }, gradientmap: { gradientMap: { value: null } }, fog: { fogDensity: { value: 25e-5 }, fogNear: { value: 1 }, fogFar: { value: 2e3 }, fogColor: { value: new Kr(16777215) } }, lights: { ambientLightColor: { value: [] }, lightProbe: { value: [] }, directionalLights: { value: [], properties: { direction: {}, color: {} } }, directionalLightShadows: { value: [], properties: { shadowBias: {}, shadowNormalBias: {}, shadowRadius: {}, shadowMapSize: {} } }, directionalShadowMap: { value: [] }, directionalShadowMatrix: { value: [] }, spotLights: { value: [], properties: { color: {}, position: {}, direction: {}, distance: {}, coneCos: {}, penumbraCos: {}, decay: {} } }, spotLightShadows: { value: [], properties: { shadowBias: {}, shadowNormalBias: {}, shadowRadius: {}, shadowMapSize: {} } }, spotLightMap: { value: [] }, spotShadowMap: { value: [] }, spotLightMatrix: { value: [] }, pointLights: { value: [], properties: { color: {}, position: {}, decay: {}, distance: {} } }, pointLightShadows: { value: [], properties: { shadowBias: {}, shadowNormalBias: {}, shadowRadius: {}, shadowMapSize: {}, shadowCameraNear: {}, shadowCameraFar: {} } }, pointShadowMap: { value: [] }, pointShadowMatrix: { value: [] }, hemisphereLights: { value: [], properties: { direction: {}, skyColor: {}, groundColor: {} } }, rectAreaLights: { value: [], properties: { color: {}, position: {}, width: {}, height: {} } }, ltc_1: { value: null }, ltc_2: { value: null } }, points: { diffuse: { value: new Kr(16777215) }, opacity: { value: 1 }, size: { value: 1 }, scale: { value: 1 }, map: { value: null }, alphaMap: { value: null }, alphaMapTransform: { value: new ei() }, alphaTest: { value: 0 }, uvTransform: { value: new ei() } }, sprite: { diffuse: { value: new Kr(16777215) }, opacity: { value: 1 }, center: { value: new ti(0.5, 0.5) }, rotation: { value: 0 }, map: { value: null }, mapTransform: { value: new ei() }, alphaMap: { value: null }, alphaMapTransform: { value: new ei() }, alphaTest: { value: 0 } } };
  var _a = { basic: { uniforms: Zs([ga.common, ga.specularmap, ga.envmap, ga.aomap, ga.lightmap, ga.fog]), vertexShader: fa.meshbasic_vert, fragmentShader: fa.meshbasic_frag }, lambert: { uniforms: Zs([ga.common, ga.specularmap, ga.envmap, ga.aomap, ga.lightmap, ga.emissivemap, ga.bumpmap, ga.normalmap, ga.displacementmap, ga.fog, ga.lights, { emissive: { value: new Kr(0) } }]), vertexShader: fa.meshlambert_vert, fragmentShader: fa.meshlambert_frag }, phong: { uniforms: Zs([ga.common, ga.specularmap, ga.envmap, ga.aomap, ga.lightmap, ga.emissivemap, ga.bumpmap, ga.normalmap, ga.displacementmap, ga.fog, ga.lights, { emissive: { value: new Kr(0) }, specular: { value: new Kr(1118481) }, shininess: { value: 30 } }]), vertexShader: fa.meshphong_vert, fragmentShader: fa.meshphong_frag }, standard: { uniforms: Zs([ga.common, ga.envmap, ga.aomap, ga.lightmap, ga.emissivemap, ga.bumpmap, ga.normalmap, ga.displacementmap, ga.roughnessmap, ga.metalnessmap, ga.fog, ga.lights, { emissive: { value: new Kr(0) }, roughness: { value: 1 }, metalness: { value: 0 }, envMapIntensity: { value: 1 } }]), vertexShader: fa.meshphysical_vert, fragmentShader: fa.meshphysical_frag }, toon: { uniforms: Zs([ga.common, ga.aomap, ga.lightmap, ga.emissivemap, ga.bumpmap, ga.normalmap, ga.displacementmap, ga.gradientmap, ga.fog, ga.lights, { emissive: { value: new Kr(0) } }]), vertexShader: fa.meshtoon_vert, fragmentShader: fa.meshtoon_frag }, matcap: { uniforms: Zs([ga.common, ga.bumpmap, ga.normalmap, ga.displacementmap, ga.fog, { matcap: { value: null } }]), vertexShader: fa.meshmatcap_vert, fragmentShader: fa.meshmatcap_frag }, points: { uniforms: Zs([ga.points, ga.fog]), vertexShader: fa.points_vert, fragmentShader: fa.points_frag }, dashed: { uniforms: Zs([ga.common, ga.fog, { scale: { value: 1 }, dashSize: { value: 1 }, totalSize: { value: 2 } }]), vertexShader: fa.linedashed_vert, fragmentShader: fa.linedashed_frag }, depth: { uniforms: Zs([ga.common, ga.displacementmap]), vertexShader: fa.depth_vert, fragmentShader: fa.depth_frag }, normal: { uniforms: Zs([ga.common, ga.bumpmap, ga.normalmap, ga.displacementmap, { opacity: { value: 1 } }]), vertexShader: fa.meshnormal_vert, fragmentShader: fa.meshnormal_frag }, sprite: { uniforms: Zs([ga.sprite, ga.fog]), vertexShader: fa.sprite_vert, fragmentShader: fa.sprite_frag }, background: { uniforms: { uvTransform: { value: new ei() }, t2D: { value: null }, backgroundIntensity: { value: 1 } }, vertexShader: fa.background_vert, fragmentShader: fa.background_frag }, backgroundCube: { uniforms: { envMap: { value: null }, flipEnvMap: { value: -1 }, backgroundBlurriness: { value: 0 }, backgroundIntensity: { value: 1 } }, vertexShader: fa.backgroundCube_vert, fragmentShader: fa.backgroundCube_frag }, cube: { uniforms: { tCube: { value: null }, tFlip: { value: -1 }, opacity: { value: 1 } }, vertexShader: fa.cube_vert, fragmentShader: fa.cube_frag }, equirect: { uniforms: { tEquirect: { value: null } }, vertexShader: fa.equirect_vert, fragmentShader: fa.equirect_frag }, distanceRGBA: { uniforms: Zs([ga.common, ga.displacementmap, { referencePosition: { value: new Ui() }, nearDistance: { value: 1 }, farDistance: { value: 1e3 } }]), vertexShader: fa.distanceRGBA_vert, fragmentShader: fa.distanceRGBA_frag }, shadow: { uniforms: Zs([ga.lights, ga.fog, { color: { value: new Kr(0) }, opacity: { value: 1 } }]), vertexShader: fa.shadow_vert, fragmentShader: fa.shadow_frag } };
  _a.physical = { uniforms: Zs([_a.standard.uniforms, { clearcoat: { value: 0 }, clearcoatMap: { value: null }, clearcoatMapTransform: { value: new ei() }, clearcoatNormalMap: { value: null }, clearcoatNormalMapTransform: { value: new ei() }, clearcoatNormalScale: { value: new ti(1, 1) }, clearcoatRoughness: { value: 0 }, clearcoatRoughnessMap: { value: null }, clearcoatRoughnessMapTransform: { value: new ei() }, iridescence: { value: 0 }, iridescenceMap: { value: null }, iridescenceMapTransform: { value: new ei() }, iridescenceIOR: { value: 1.3 }, iridescenceThicknessMinimum: { value: 100 }, iridescenceThicknessMaximum: { value: 400 }, iridescenceThicknessMap: { value: null }, iridescenceThicknessMapTransform: { value: new ei() }, sheen: { value: 0 }, sheenColor: { value: new Kr(0) }, sheenColorMap: { value: null }, sheenColorMapTransform: { value: new ei() }, sheenRoughness: { value: 1 }, sheenRoughnessMap: { value: null }, sheenRoughnessMapTransform: { value: new ei() }, transmission: { value: 0 }, transmissionMap: { value: null }, transmissionMapTransform: { value: new ei() }, transmissionSamplerSize: { value: new ti() }, transmissionSamplerMap: { value: null }, thickness: { value: 0 }, thicknessMap: { value: null }, thicknessMapTransform: { value: new ei() }, attenuationDistance: { value: 0 }, attenuationColor: { value: new Kr(0) }, specularColor: { value: new Kr(1, 1, 1) }, specularColorMap: { value: null }, specularColorMapTransform: { value: new ei() }, specularIntensity: { value: 1 }, specularIntensityMap: { value: null }, specularIntensityMapTransform: { value: new ei() }, anisotropyVector: { value: new ti() }, anisotropyMap: { value: null }, anisotropyMapTransform: { value: new ei() } }]), vertexShader: fa.meshphysical_vert, fragmentShader: fa.meshphysical_frag };
  var va = { r: 0, b: 0, g: 0 };
  function xa(t2, e, n, i, r, s, a) {
    const o = new Kr(0);
    let l2, c2, h2 = true === s ? 0 : 1, p2 = null, m = 0, f = null;
    function g(e2, n2) {
      e2.getRGB(va, Js(t2)), i.buffers.color.setClear(va.r, va.g, va.b, n2, a);
    }
    return { getClearColor: function() {
      return o;
    }, setClearColor: function(t3, e2 = 1) {
      o.set(t3), h2 = e2, g(o, h2);
    }, getClearAlpha: function() {
      return h2;
    }, setClearAlpha: function(t3) {
      h2 = t3, g(o, h2);
    }, render: function(s2, _) {
      let v = false, x = true === _.isScene ? _.background : null;
      if (x && x.isTexture) {
        x = (_.backgroundBlurriness > 0 ? n : e).get(x);
      }
      null === x ? g(o, h2) : x && x.isColor && (g(x, 1), v = true);
      const y = t2.xr.getEnvironmentBlendMode();
      "additive" === y ? i.buffers.color.setClear(0, 0, 0, 1, a) : "alpha-blend" === y && i.buffers.color.setClear(0, 0, 0, 0, a), (t2.autoClear || v) && t2.clear(t2.autoClearColor, t2.autoClearDepth, t2.autoClearStencil), x && (x.isCubeTexture || x.mapping === dt) ? (void 0 === c2 && (c2 = new Xs(new qs(1, 1, 1), new $s({ name: "BackgroundCubeMaterial", uniforms: Ys(_a.backgroundCube.uniforms), vertexShader: _a.backgroundCube.vertexShader, fragmentShader: _a.backgroundCube.fragmentShader, side: d, depthTest: false, depthWrite: false, fog: false })), c2.geometry.deleteAttribute("normal"), c2.geometry.deleteAttribute("uv"), c2.onBeforeRender = function(t3, e2, n2) {
        this.matrixWorld.copyPosition(n2.matrixWorld);
      }, Object.defineProperty(c2.material, "envMap", { get: function() {
        return this.uniforms.envMap.value;
      } }), r.update(c2)), c2.material.uniforms.envMap.value = x, c2.material.uniforms.flipEnvMap.value = x.isCubeTexture && false === x.isRenderTargetTexture ? -1 : 1, c2.material.uniforms.backgroundBlurriness.value = _.backgroundBlurriness, c2.material.uniforms.backgroundIntensity.value = _.backgroundIntensity, c2.material.toneMapped = mi.getTransfer(x.colorSpace) !== $e, p2 === x && m === x.version && f === t2.toneMapping || (c2.material.needsUpdate = true, p2 = x, m = x.version, f = t2.toneMapping), c2.layers.enableAll(), s2.unshift(c2, c2.geometry, c2.material, 0, 0, null)) : x && x.isTexture && (void 0 === l2 && (l2 = new Xs(new ma(2, 2), new $s({ name: "BackgroundMaterial", uniforms: Ys(_a.background.uniforms), vertexShader: _a.background.vertexShader, fragmentShader: _a.background.fragmentShader, side: u, depthTest: false, depthWrite: false, fog: false })), l2.geometry.deleteAttribute("normal"), Object.defineProperty(l2.material, "map", { get: function() {
        return this.uniforms.t2D.value;
      } }), r.update(l2)), l2.material.uniforms.t2D.value = x, l2.material.uniforms.backgroundIntensity.value = _.backgroundIntensity, l2.material.toneMapped = mi.getTransfer(x.colorSpace) !== $e, true === x.matrixAutoUpdate && x.updateMatrix(), l2.material.uniforms.uvTransform.value.copy(x.matrix), p2 === x && m === x.version && f === t2.toneMapping || (l2.material.needsUpdate = true, p2 = x, m = x.version, f = t2.toneMapping), l2.layers.enableAll(), s2.unshift(l2, l2.geometry, l2.material, 0, 0, null));
    } };
  }
  function ya(t2, e, n, i) {
    const r = t2.getParameter(t2.MAX_VERTEX_ATTRIBS), s = i.isWebGL2 ? null : e.get("OES_vertex_array_object"), a = i.isWebGL2 || null !== s, o = {}, l2 = p2(null);
    let c2 = l2, h2 = false;
    function u2(e2) {
      return i.isWebGL2 ? t2.bindVertexArray(e2) : s.bindVertexArrayOES(e2);
    }
    function d2(e2) {
      return i.isWebGL2 ? t2.deleteVertexArray(e2) : s.deleteVertexArrayOES(e2);
    }
    function p2(t3) {
      const e2 = [], n2 = [], i2 = [];
      for (let t4 = 0; t4 < r; t4++) e2[t4] = 0, n2[t4] = 0, i2[t4] = 0;
      return { geometry: null, program: null, wireframe: false, newAttributes: e2, enabledAttributes: n2, attributeDivisors: i2, object: t3, attributes: {}, index: null };
    }
    function m() {
      const t3 = c2.newAttributes;
      for (let e2 = 0, n2 = t3.length; e2 < n2; e2++) t3[e2] = 0;
    }
    function f(t3) {
      g(t3, 0);
    }
    function g(n2, r2) {
      const s2 = c2.newAttributes, a2 = c2.enabledAttributes, o2 = c2.attributeDivisors;
      if (s2[n2] = 1, 0 === a2[n2] && (t2.enableVertexAttribArray(n2), a2[n2] = 1), o2[n2] !== r2) {
        (i.isWebGL2 ? t2 : e.get("ANGLE_instanced_arrays"))[i.isWebGL2 ? "vertexAttribDivisor" : "vertexAttribDivisorANGLE"](n2, r2), o2[n2] = r2;
      }
    }
    function _() {
      const e2 = c2.newAttributes, n2 = c2.enabledAttributes;
      for (let i2 = 0, r2 = n2.length; i2 < r2; i2++) n2[i2] !== e2[i2] && (t2.disableVertexAttribArray(i2), n2[i2] = 0);
    }
    function v(e2, n2, i2, r2, s2, a2, o2) {
      true === o2 ? t2.vertexAttribIPointer(e2, n2, i2, s2, a2) : t2.vertexAttribPointer(e2, n2, i2, r2, s2, a2);
    }
    function x() {
      y(), h2 = true, c2 !== l2 && (c2 = l2, u2(c2.object));
    }
    function y() {
      l2.geometry = null, l2.program = null, l2.wireframe = false;
    }
    return { setup: function(r2, l3, d3, x2, y2) {
      let M2 = false;
      if (a) {
        const e2 = function(e3, n2, r3) {
          const a2 = true === r3.wireframe;
          let l4 = o[e3.id];
          void 0 === l4 && (l4 = {}, o[e3.id] = l4);
          let c3 = l4[n2.id];
          void 0 === c3 && (c3 = {}, l4[n2.id] = c3);
          let h3 = c3[a2];
          void 0 === h3 && (h3 = p2(i.isWebGL2 ? t2.createVertexArray() : s.createVertexArrayOES()), c3[a2] = h3);
          return h3;
        }(x2, d3, l3);
        c2 !== e2 && (c2 = e2, u2(c2.object)), M2 = function(t3, e3, n2, i2) {
          const r3 = c2.attributes, s2 = e3.attributes;
          let a2 = 0;
          const o2 = n2.getAttributes();
          for (const e4 in o2) {
            if (o2[e4].location >= 0) {
              const n3 = r3[e4];
              let i3 = s2[e4];
              if (void 0 === i3 && ("instanceMatrix" === e4 && t3.instanceMatrix && (i3 = t3.instanceMatrix), "instanceColor" === e4 && t3.instanceColor && (i3 = t3.instanceColor)), void 0 === n3) return true;
              if (n3.attribute !== i3) return true;
              if (i3 && n3.data !== i3.data) return true;
              a2++;
            }
          }
          return c2.attributesNum !== a2 || c2.index !== i2;
        }(r2, x2, d3, y2), M2 && function(t3, e3, n2, i2) {
          const r3 = {}, s2 = e3.attributes;
          let a2 = 0;
          const o2 = n2.getAttributes();
          for (const e4 in o2) {
            if (o2[e4].location >= 0) {
              let n3 = s2[e4];
              void 0 === n3 && ("instanceMatrix" === e4 && t3.instanceMatrix && (n3 = t3.instanceMatrix), "instanceColor" === e4 && t3.instanceColor && (n3 = t3.instanceColor));
              const i3 = {};
              i3.attribute = n3, n3 && n3.data && (i3.data = n3.data), r3[e4] = i3, a2++;
            }
          }
          c2.attributes = r3, c2.attributesNum = a2, c2.index = i2;
        }(r2, x2, d3, y2);
      } else {
        const t3 = true === l3.wireframe;
        c2.geometry === x2.id && c2.program === d3.id && c2.wireframe === t3 || (c2.geometry = x2.id, c2.program = d3.id, c2.wireframe = t3, M2 = true);
      }
      null !== y2 && n.update(y2, t2.ELEMENT_ARRAY_BUFFER), (M2 || h2) && (h2 = false, function(r3, s2, a2, o2) {
        if (false === i.isWebGL2 && (r3.isInstancedMesh || o2.isInstancedBufferGeometry) && null === e.get("ANGLE_instanced_arrays")) return;
        m();
        const l4 = o2.attributes, c3 = a2.getAttributes(), h3 = s2.defaultAttributeValues;
        for (const e2 in c3) {
          const s3 = c3[e2];
          if (s3.location >= 0) {
            let a3 = l4[e2];
            if (void 0 === a3 && ("instanceMatrix" === e2 && r3.instanceMatrix && (a3 = r3.instanceMatrix), "instanceColor" === e2 && r3.instanceColor && (a3 = r3.instanceColor)), void 0 !== a3) {
              const e3 = a3.normalized, l5 = a3.itemSize, c4 = n.get(a3);
              if (void 0 === c4) continue;
              const h4 = c4.buffer, u3 = c4.type, d4 = c4.bytesPerElement, p3 = true === i.isWebGL2 && (u3 === t2.INT || u3 === t2.UNSIGNED_INT || a3.gpuType === Pt);
              if (a3.isInterleavedBufferAttribute) {
                const n2 = a3.data, i2 = n2.stride, c5 = a3.offset;
                if (n2.isInstancedInterleavedBuffer) {
                  for (let t3 = 0; t3 < s3.locationSize; t3++) g(s3.location + t3, n2.meshPerAttribute);
                  true !== r3.isInstancedMesh && void 0 === o2._maxInstanceCount && (o2._maxInstanceCount = n2.meshPerAttribute * n2.count);
                } else for (let t3 = 0; t3 < s3.locationSize; t3++) f(s3.location + t3);
                t2.bindBuffer(t2.ARRAY_BUFFER, h4);
                for (let t3 = 0; t3 < s3.locationSize; t3++) v(s3.location + t3, l5 / s3.locationSize, u3, e3, i2 * d4, (c5 + l5 / s3.locationSize * t3) * d4, p3);
              } else {
                if (a3.isInstancedBufferAttribute) {
                  for (let t3 = 0; t3 < s3.locationSize; t3++) g(s3.location + t3, a3.meshPerAttribute);
                  true !== r3.isInstancedMesh && void 0 === o2._maxInstanceCount && (o2._maxInstanceCount = a3.meshPerAttribute * a3.count);
                } else for (let t3 = 0; t3 < s3.locationSize; t3++) f(s3.location + t3);
                t2.bindBuffer(t2.ARRAY_BUFFER, h4);
                for (let t3 = 0; t3 < s3.locationSize; t3++) v(s3.location + t3, l5 / s3.locationSize, u3, e3, l5 * d4, l5 / s3.locationSize * t3 * d4, p3);
              }
            } else if (void 0 !== h3) {
              const n2 = h3[e2];
              if (void 0 !== n2) switch (n2.length) {
                case 2:
                  t2.vertexAttrib2fv(s3.location, n2);
                  break;
                case 3:
                  t2.vertexAttrib3fv(s3.location, n2);
                  break;
                case 4:
                  t2.vertexAttrib4fv(s3.location, n2);
                  break;
                default:
                  t2.vertexAttrib1fv(s3.location, n2);
              }
            }
          }
        }
        _();
      }(r2, l3, d3, x2), null !== y2 && t2.bindBuffer(t2.ELEMENT_ARRAY_BUFFER, n.get(y2).buffer));
    }, reset: x, resetDefaultState: y, dispose: function() {
      x();
      for (const t3 in o) {
        const e2 = o[t3];
        for (const t4 in e2) {
          const n2 = e2[t4];
          for (const t5 in n2) d2(n2[t5].object), delete n2[t5];
          delete e2[t4];
        }
        delete o[t3];
      }
    }, releaseStatesOfGeometry: function(t3) {
      if (void 0 === o[t3.id]) return;
      const e2 = o[t3.id];
      for (const t4 in e2) {
        const n2 = e2[t4];
        for (const t5 in n2) d2(n2[t5].object), delete n2[t5];
        delete e2[t4];
      }
      delete o[t3.id];
    }, releaseStatesOfProgram: function(t3) {
      for (const e2 in o) {
        const n2 = o[e2];
        if (void 0 === n2[t3.id]) continue;
        const i2 = n2[t3.id];
        for (const t4 in i2) d2(i2[t4].object), delete i2[t4];
        delete n2[t3.id];
      }
    }, initAttributes: m, enableAttribute: f, disableUnusedAttributes: _ };
  }
  function Ma(t2, e, n, i) {
    const r = i.isWebGL2;
    let s;
    this.setMode = function(t3) {
      s = t3;
    }, this.render = function(e2, i2) {
      t2.drawArrays(s, e2, i2), n.update(i2, s, 1);
    }, this.renderInstances = function(i2, a, o) {
      if (0 === o) return;
      let l2, c2;
      if (r) l2 = t2, c2 = "drawArraysInstanced";
      else if (l2 = e.get("ANGLE_instanced_arrays"), c2 = "drawArraysInstancedANGLE", null === l2) return void console.error("THREE.WebGLBufferRenderer: using THREE.InstancedBufferGeometry but hardware does not support extension ANGLE_instanced_arrays.");
      l2[c2](s, i2, a, o), n.update(a, s, o);
    }, this.renderMultiDraw = function(t3, i2, r2) {
      if (0 === r2) return;
      const a = e.get("WEBGL_multi_draw");
      if (null === a) for (let e2 = 0; e2 < r2; e2++) this.render(t3[e2], i2[e2]);
      else {
        a.multiDrawArraysWEBGL(s, t3, 0, i2, 0, r2);
        let e2 = 0;
        for (let t4 = 0; t4 < r2; t4++) e2 += i2[t4];
        n.update(e2, s, 1);
      }
    };
  }
  function Sa(t2, e, n) {
    let i;
    function r(e2) {
      if ("highp" === e2) {
        if (t2.getShaderPrecisionFormat(t2.VERTEX_SHADER, t2.HIGH_FLOAT).precision > 0 && t2.getShaderPrecisionFormat(t2.FRAGMENT_SHADER, t2.HIGH_FLOAT).precision > 0) return "highp";
        e2 = "mediump";
      }
      return "mediump" === e2 && t2.getShaderPrecisionFormat(t2.VERTEX_SHADER, t2.MEDIUM_FLOAT).precision > 0 && t2.getShaderPrecisionFormat(t2.FRAGMENT_SHADER, t2.MEDIUM_FLOAT).precision > 0 ? "mediump" : "lowp";
    }
    const s = "undefined" != typeof WebGL2RenderingContext && "WebGL2RenderingContext" === t2.constructor.name;
    let a = void 0 !== n.precision ? n.precision : "highp";
    const o = r(a);
    o !== a && (console.warn("THREE.WebGLRenderer:", a, "not supported, using", o, "instead."), a = o);
    const l2 = s || e.has("WEBGL_draw_buffers"), c2 = true === n.logarithmicDepthBuffer, h2 = t2.getParameter(t2.MAX_TEXTURE_IMAGE_UNITS), u2 = t2.getParameter(t2.MAX_VERTEX_TEXTURE_IMAGE_UNITS), d2 = t2.getParameter(t2.MAX_TEXTURE_SIZE), p2 = t2.getParameter(t2.MAX_CUBE_MAP_TEXTURE_SIZE), m = t2.getParameter(t2.MAX_VERTEX_ATTRIBS), f = t2.getParameter(t2.MAX_VERTEX_UNIFORM_VECTORS), g = t2.getParameter(t2.MAX_VARYING_VECTORS), _ = t2.getParameter(t2.MAX_FRAGMENT_UNIFORM_VECTORS), v = u2 > 0, x = s || e.has("OES_texture_float");
    return { isWebGL2: s, drawBuffers: l2, getMaxAnisotropy: function() {
      if (void 0 !== i) return i;
      if (true === e.has("EXT_texture_filter_anisotropic")) {
        const n2 = e.get("EXT_texture_filter_anisotropic");
        i = t2.getParameter(n2.MAX_TEXTURE_MAX_ANISOTROPY_EXT);
      } else i = 0;
      return i;
    }, getMaxPrecision: r, precision: a, logarithmicDepthBuffer: c2, maxTextures: h2, maxVertexTextures: u2, maxTextureSize: d2, maxCubemapSize: p2, maxAttributes: m, maxVertexUniforms: f, maxVaryings: g, maxFragmentUniforms: _, vertexTextures: v, floatFragmentTextures: x, floatVertexTextures: v && x, maxSamples: s ? t2.getParameter(t2.MAX_SAMPLES) : 0 };
  }
  function ba(t2) {
    const e = this;
    let n = null, i = 0, r = false, s = false;
    const a = new la(), o = new ei(), l2 = { value: null, needsUpdate: false };
    function c2(t3, n2, i2, r2) {
      const s2 = null !== t3 ? t3.length : 0;
      let c3 = null;
      if (0 !== s2) {
        if (c3 = l2.value, true !== r2 || null === c3) {
          const e2 = i2 + 4 * s2, r3 = n2.matrixWorldInverse;
          o.getNormalMatrix(r3), (null === c3 || c3.length < e2) && (c3 = new Float32Array(e2));
          for (let e3 = 0, n3 = i2; e3 !== s2; ++e3, n3 += 4) a.copy(t3[e3]).applyMatrix4(r3, o), a.normal.toArray(c3, n3), c3[n3 + 3] = a.constant;
        }
        l2.value = c3, l2.needsUpdate = true;
      }
      return e.numPlanes = s2, e.numIntersection = 0, c3;
    }
    this.uniform = l2, this.numPlanes = 0, this.numIntersection = 0, this.init = function(t3, e2) {
      const n2 = 0 !== t3.length || e2 || 0 !== i || r;
      return r = e2, i = t3.length, n2;
    }, this.beginShadows = function() {
      s = true, c2(null);
    }, this.endShadows = function() {
      s = false;
    }, this.setGlobalState = function(t3, e2) {
      n = c2(t3, e2, 0);
    }, this.setState = function(a2, o2, h2) {
      const u2 = a2.clippingPlanes, d2 = a2.clipIntersection, p2 = a2.clipShadows, m = t2.get(a2);
      if (!r || null === u2 || 0 === u2.length || s && !p2) s ? c2(null) : function() {
        l2.value !== n && (l2.value = n, l2.needsUpdate = i > 0);
        e.numPlanes = i, e.numIntersection = 0;
      }();
      else {
        const t3 = s ? 0 : i, e2 = 4 * t3;
        let r2 = m.clippingState || null;
        l2.value = r2, r2 = c2(u2, o2, e2, h2);
        for (let t4 = 0; t4 !== e2; ++t4) r2[t4] = n[t4];
        m.clippingState = r2, this.numIntersection = d2 ? this.numPlanes : 0, this.numPlanes += t3;
      }
    };
  }
  function Ea(t2) {
    let e = /* @__PURE__ */ new WeakMap();
    function n(t3, e2) {
      return e2 === ht ? t3.mapping = lt : e2 === ut && (t3.mapping = ct), t3;
    }
    function i(t3) {
      const n2 = t3.target;
      n2.removeEventListener("dispose", i);
      const r = e.get(n2);
      void 0 !== r && (e.delete(n2), r.dispose());
    }
    return { get: function(r) {
      if (r && r.isTexture) {
        const s = r.mapping;
        if (s === ht || s === ut) {
          if (e.has(r)) {
            return n(e.get(r).texture, r.mapping);
          }
          {
            const s2 = r.image;
            if (s2 && s2.height > 0) {
              const a = new ra(s2.height / 2);
              return a.fromEquirectangularTexture(t2, r), e.set(r, a), r.addEventListener("dispose", i), n(a.texture, r.mapping);
            }
            return null;
          }
        }
      }
      return r;
    }, dispose: function() {
      e = /* @__PURE__ */ new WeakMap();
    } };
  }
  var Ta = class extends Qs {
    constructor(t2 = -1, e = 1, n = 1, i = -1, r = 0.1, s = 2e3) {
      super(), this.isOrthographicCamera = true, this.type = "OrthographicCamera", this.zoom = 1, this.view = null, this.left = t2, this.right = e, this.top = n, this.bottom = i, this.near = r, this.far = s, this.updateProjectionMatrix();
    }
    copy(t2, e) {
      return super.copy(t2, e), this.left = t2.left, this.right = t2.right, this.top = t2.top, this.bottom = t2.bottom, this.near = t2.near, this.far = t2.far, this.zoom = t2.zoom, this.view = null === t2.view ? null : Object.assign({}, t2.view), this;
    }
    setViewOffset(t2, e, n, i, r, s) {
      null === this.view && (this.view = { enabled: true, fullWidth: 1, fullHeight: 1, offsetX: 0, offsetY: 0, width: 1, height: 1 }), this.view.enabled = true, this.view.fullWidth = t2, this.view.fullHeight = e, this.view.offsetX = n, this.view.offsetY = i, this.view.width = r, this.view.height = s, this.updateProjectionMatrix();
    }
    clearViewOffset() {
      null !== this.view && (this.view.enabled = false), this.updateProjectionMatrix();
    }
    updateProjectionMatrix() {
      const t2 = (this.right - this.left) / (2 * this.zoom), e = (this.top - this.bottom) / (2 * this.zoom), n = (this.right + this.left) / 2, i = (this.top + this.bottom) / 2;
      let r = n - t2, s = n + t2, a = i + e, o = i - e;
      if (null !== this.view && this.view.enabled) {
        const t3 = (this.right - this.left) / this.view.fullWidth / this.zoom, e2 = (this.top - this.bottom) / this.view.fullHeight / this.zoom;
        r += t3 * this.view.offsetX, s = r + t3 * this.view.width, a -= e2 * this.view.offsetY, o = a - e2 * this.view.height;
      }
      this.projectionMatrix.makeOrthographic(r, s, a, o, this.near, this.far, this.coordinateSystem), this.projectionMatrixInverse.copy(this.projectionMatrix).invert();
    }
    toJSON(t2) {
      const e = super.toJSON(t2);
      return e.object.zoom = this.zoom, e.object.left = this.left, e.object.right = this.right, e.object.top = this.top, e.object.bottom = this.bottom, e.object.near = this.near, e.object.far = this.far, null !== this.view && (e.object.view = Object.assign({}, this.view)), e;
    }
  };
  var wa = [0.125, 0.215, 0.35, 0.446, 0.526, 0.582];
  var Aa = 20;
  var Ra = new Ta();
  var Ca = new Kr();
  var Pa = null;
  var La = 0;
  var Ia = 0;
  var Ua = (1 + Math.sqrt(5)) / 2;
  var Na = 1 / Ua;
  var Da = [new Ui(1, 1, 1), new Ui(-1, 1, 1), new Ui(1, 1, -1), new Ui(-1, 1, -1), new Ui(0, Ua, Na), new Ui(0, Ua, -Na), new Ui(Na, 0, Ua), new Ui(-Na, 0, Ua), new Ui(Ua, Na, 0), new Ui(-Ua, Na, 0)];
  var Oa = class {
    constructor(t2) {
      this._renderer = t2, this._pingPongRenderTarget = null, this._lodMax = 0, this._cubeSize = 0, this._lodPlanes = [], this._sizeLods = [], this._sigmas = [], this._blurMaterial = null, this._cubemapMaterial = null, this._equirectMaterial = null, this._compileMaterial(this._blurMaterial);
    }
    fromScene(t2, e = 0, n = 0.1, i = 100) {
      Pa = this._renderer.getRenderTarget(), La = this._renderer.getActiveCubeFace(), Ia = this._renderer.getActiveMipmapLevel(), this._setSize(256);
      const r = this._allocateTargets();
      return r.depthBuffer = true, this._sceneToCubeUV(t2, n, i, r), e > 0 && this._blur(r, 0, 0, e), this._applyPMREM(r), this._cleanup(r), r;
    }
    fromEquirectangular(t2, e = null) {
      return this._fromTexture(t2, e);
    }
    fromCubemap(t2, e = null) {
      return this._fromTexture(t2, e);
    }
    compileCubemapShader() {
      null === this._cubemapMaterial && (this._cubemapMaterial = Ha(), this._compileMaterial(this._cubemapMaterial));
    }
    compileEquirectangularShader() {
      null === this._equirectMaterial && (this._equirectMaterial = za(), this._compileMaterial(this._equirectMaterial));
    }
    dispose() {
      this._dispose(), null !== this._cubemapMaterial && this._cubemapMaterial.dispose(), null !== this._equirectMaterial && this._equirectMaterial.dispose();
    }
    _setSize(t2) {
      this._lodMax = Math.floor(Math.log2(t2)), this._cubeSize = Math.pow(2, this._lodMax);
    }
    _dispose() {
      null !== this._blurMaterial && this._blurMaterial.dispose(), null !== this._pingPongRenderTarget && this._pingPongRenderTarget.dispose();
      for (let t2 = 0; t2 < this._lodPlanes.length; t2++) this._lodPlanes[t2].dispose();
    }
    _cleanup(t2) {
      this._renderer.setRenderTarget(Pa, La, Ia), t2.scissorTest = false, Ba(t2, 0, 0, t2.width, t2.height);
    }
    _fromTexture(t2, e) {
      t2.mapping === lt || t2.mapping === ct ? this._setSize(0 === t2.image.length ? 16 : t2.image[0].width || t2.image[0].image.width) : this._setSize(t2.image.width / 4), Pa = this._renderer.getRenderTarget(), La = this._renderer.getActiveCubeFace(), Ia = this._renderer.getActiveMipmapLevel();
      const n = e || this._allocateTargets();
      return this._textureToCubeUV(t2, n), this._applyPMREM(n), this._cleanup(n), n;
    }
    _allocateTargets() {
      const t2 = 3 * Math.max(this._cubeSize, 112), e = 4 * this._cubeSize, n = { magFilter: Mt, minFilter: Mt, generateMipmaps: false, type: Ut, format: Bt, colorSpace: Ye, depthBuffer: false }, i = Fa(t2, e, n);
      if (null === this._pingPongRenderTarget || this._pingPongRenderTarget.width !== t2 || this._pingPongRenderTarget.height !== e) {
        null !== this._pingPongRenderTarget && this._dispose(), this._pingPongRenderTarget = Fa(t2, e, n);
        const { _lodMax: i2 } = this;
        ({ sizeLods: this._sizeLods, lodPlanes: this._lodPlanes, sigmas: this._sigmas } = function(t3) {
          const e2 = [], n2 = [], i3 = [];
          let r = t3;
          const s = t3 - 4 + 1 + wa.length;
          for (let a = 0; a < s; a++) {
            const s2 = Math.pow(2, r);
            n2.push(s2);
            let o = 1 / s2;
            a > t3 - 4 ? o = wa[a - t3 + 4 - 1] : 0 === a && (o = 0), i3.push(o);
            const l2 = 1 / (s2 - 2), c2 = -l2, h2 = 1 + l2, u2 = [c2, c2, h2, c2, h2, h2, c2, c2, h2, h2, c2, h2], d2 = 6, p2 = 6, m = 3, f = 2, g = 1, _ = new Float32Array(m * p2 * d2), v = new Float32Array(f * p2 * d2), x = new Float32Array(g * p2 * d2);
            for (let t4 = 0; t4 < d2; t4++) {
              const e3 = t4 % 3 * 2 / 3 - 1, n3 = t4 > 2 ? 0 : -1, i4 = [e3, n3, 0, e3 + 2 / 3, n3, 0, e3 + 2 / 3, n3 + 1, 0, e3, n3, 0, e3 + 2 / 3, n3 + 1, 0, e3, n3 + 1, 0];
              _.set(i4, m * p2 * t4), v.set(u2, f * p2 * t4);
              const r2 = [t4, t4, t4, t4, t4, t4];
              x.set(r2, g * p2 * t4);
            }
            const y = new As();
            y.setAttribute("position", new cs(_, m)), y.setAttribute("uv", new cs(v, f)), y.setAttribute("faceIndex", new cs(x, g)), e2.push(y), r > 4 && r--;
          }
          return { lodPlanes: e2, sizeLods: n2, sigmas: i3 };
        }(i2)), this._blurMaterial = function(t3, e2, n2) {
          const i3 = new Float32Array(Aa), r = new Ui(0, 1, 0), s = new $s({ name: "SphericalGaussianBlur", defines: { n: Aa, CUBEUV_TEXEL_WIDTH: 1 / e2, CUBEUV_TEXEL_HEIGHT: 1 / n2, CUBEUV_MAX_MIP: `${t3}.0` }, uniforms: { envMap: { value: null }, samples: { value: 1 }, weights: { value: i3 }, latitudinal: { value: false }, dTheta: { value: 0 }, mipInt: { value: 0 }, poleAxis: { value: r } }, vertexShader: Va(), fragmentShader: "\n\n			precision mediump float;\n			precision mediump int;\n\n			varying vec3 vOutputDirection;\n\n			uniform sampler2D envMap;\n			uniform int samples;\n			uniform float weights[ n ];\n			uniform bool latitudinal;\n			uniform float dTheta;\n			uniform float mipInt;\n			uniform vec3 poleAxis;\n\n			#define ENVMAP_TYPE_CUBE_UV\n			#include <cube_uv_reflection_fragment>\n\n			vec3 getSample( float theta, vec3 axis ) {\n\n				float cosTheta = cos( theta );\n				// Rodrigues' axis-angle rotation\n				vec3 sampleDirection = vOutputDirection * cosTheta\n					+ cross( axis, vOutputDirection ) * sin( theta )\n					+ axis * dot( axis, vOutputDirection ) * ( 1.0 - cosTheta );\n\n				return bilinearCubeUV( envMap, sampleDirection, mipInt );\n\n			}\n\n			void main() {\n\n				vec3 axis = latitudinal ? poleAxis : cross( poleAxis, vOutputDirection );\n\n				if ( all( equal( axis, vec3( 0.0 ) ) ) ) {\n\n					axis = vec3( vOutputDirection.z, 0.0, - vOutputDirection.x );\n\n				}\n\n				axis = normalize( axis );\n\n				gl_FragColor = vec4( 0.0, 0.0, 0.0, 1.0 );\n				gl_FragColor.rgb += weights[ 0 ] * getSample( 0.0, axis );\n\n				for ( int i = 1; i < n; i++ ) {\n\n					if ( i >= samples ) {\n\n						break;\n\n					}\n\n					float theta = dTheta * float( i );\n					gl_FragColor.rgb += weights[ i ] * getSample( -1.0 * theta, axis );\n					gl_FragColor.rgb += weights[ i ] * getSample( theta, axis );\n\n				}\n\n			}\n		", blending: 0, depthTest: false, depthWrite: false });
          return s;
        }(i2, t2, e);
      }
      return i;
    }
    _compileMaterial(t2) {
      const e = new Xs(this._lodPlanes[0], t2);
      this._renderer.compile(e, Ra);
    }
    _sceneToCubeUV(t2, e, n, i) {
      const r = new ta(90, 1, e, n), s = [1, -1, 1, 1, 1, 1], a = [1, 1, 1, -1, -1, -1], o = this._renderer, l2 = o.autoClear, c2 = o.toneMapping;
      o.getClearColor(Ca), o.toneMapping = $, o.autoClear = false;
      const h2 = new es({ name: "PMREM.Background", side: d, depthWrite: false, depthTest: false }), u2 = new Xs(new qs(), h2);
      let p2 = false;
      const m = t2.background;
      m ? m.isColor && (h2.color.copy(m), t2.background = null, p2 = true) : (h2.color.copy(Ca), p2 = true);
      for (let e2 = 0; e2 < 6; e2++) {
        const n2 = e2 % 3;
        0 === n2 ? (r.up.set(0, s[e2], 0), r.lookAt(a[e2], 0, 0)) : 1 === n2 ? (r.up.set(0, 0, s[e2]), r.lookAt(0, a[e2], 0)) : (r.up.set(0, s[e2], 0), r.lookAt(0, 0, a[e2]));
        const l3 = this._cubeSize;
        Ba(i, n2 * l3, e2 > 2 ? l3 : 0, l3, l3), o.setRenderTarget(i), p2 && o.render(u2, r), o.render(t2, r);
      }
      u2.geometry.dispose(), u2.material.dispose(), o.toneMapping = c2, o.autoClear = l2, t2.background = m;
    }
    _textureToCubeUV(t2, e) {
      const n = this._renderer, i = t2.mapping === lt || t2.mapping === ct;
      i ? (null === this._cubemapMaterial && (this._cubemapMaterial = Ha()), this._cubemapMaterial.uniforms.flipEnvMap.value = false === t2.isRenderTargetTexture ? -1 : 1) : null === this._equirectMaterial && (this._equirectMaterial = za());
      const r = i ? this._cubemapMaterial : this._equirectMaterial, s = new Xs(this._lodPlanes[0], r);
      r.uniforms.envMap.value = t2;
      const a = this._cubeSize;
      Ba(e, 0, 0, 3 * a, 2 * a), n.setRenderTarget(e), n.render(s, Ra);
    }
    _applyPMREM(t2) {
      const e = this._renderer, n = e.autoClear;
      e.autoClear = false;
      for (let e2 = 1; e2 < this._lodPlanes.length; e2++) {
        const n2 = Math.sqrt(this._sigmas[e2] * this._sigmas[e2] - this._sigmas[e2 - 1] * this._sigmas[e2 - 1]), i = Da[(e2 - 1) % Da.length];
        this._blur(t2, e2 - 1, e2, n2, i);
      }
      e.autoClear = n;
    }
    _blur(t2, e, n, i, r) {
      const s = this._pingPongRenderTarget;
      this._halfBlur(t2, s, e, n, i, "latitudinal", r), this._halfBlur(s, t2, n, n, i, "longitudinal", r);
    }
    _halfBlur(t2, e, n, i, r, s, a) {
      const o = this._renderer, l2 = this._blurMaterial;
      "latitudinal" !== s && "longitudinal" !== s && console.error("blur direction must be either latitudinal or longitudinal!");
      const c2 = new Xs(this._lodPlanes[i], l2), h2 = l2.uniforms, u2 = this._sizeLods[n] - 1, d2 = isFinite(r) ? Math.PI / (2 * u2) : 2 * Math.PI / 39, p2 = r / d2, m = isFinite(r) ? 1 + Math.floor(3 * p2) : Aa;
      m > Aa && console.warn(`sigmaRadians, ${r}, is too large and will clip, as it requested ${m} samples when the maximum is set to 20`);
      const f = [];
      let g = 0;
      for (let t3 = 0; t3 < Aa; ++t3) {
        const e2 = t3 / p2, n2 = Math.exp(-e2 * e2 / 2);
        f.push(n2), 0 === t3 ? g += n2 : t3 < m && (g += 2 * n2);
      }
      for (let t3 = 0; t3 < f.length; t3++) f[t3] = f[t3] / g;
      h2.envMap.value = t2.texture, h2.samples.value = m, h2.weights.value = f, h2.latitudinal.value = "latitudinal" === s, a && (h2.poleAxis.value = a);
      const { _lodMax: _ } = this;
      h2.dTheta.value = d2, h2.mipInt.value = _ - n;
      const v = this._sizeLods[i];
      Ba(e, 3 * v * (i > _ - 4 ? i - _ + 4 : 0), 4 * (this._cubeSize - v), 3 * v, 2 * v), o.setRenderTarget(e), o.render(c2, Ra);
    }
  };
  function Fa(t2, e, n) {
    const i = new wi(t2, e, n);
    return i.texture.mapping = dt, i.texture.name = "PMREM.cubeUv", i.scissorTest = true, i;
  }
  function Ba(t2, e, n, i, r) {
    t2.viewport.set(e, n, i, r), t2.scissor.set(e, n, i, r);
  }
  function za() {
    return new $s({ name: "EquirectangularToCubeUV", uniforms: { envMap: { value: null } }, vertexShader: Va(), fragmentShader: "\n\n			precision mediump float;\n			precision mediump int;\n\n			varying vec3 vOutputDirection;\n\n			uniform sampler2D envMap;\n\n			#include <common>\n\n			void main() {\n\n				vec3 outputDirection = normalize( vOutputDirection );\n				vec2 uv = equirectUv( outputDirection );\n\n				gl_FragColor = vec4( texture2D ( envMap, uv ).rgb, 1.0 );\n\n			}\n		", blending: 0, depthTest: false, depthWrite: false });
  }
  function Ha() {
    return new $s({ name: "CubemapToCubeUV", uniforms: { envMap: { value: null }, flipEnvMap: { value: -1 } }, vertexShader: Va(), fragmentShader: "\n\n			precision mediump float;\n			precision mediump int;\n\n			uniform float flipEnvMap;\n\n			varying vec3 vOutputDirection;\n\n			uniform samplerCube envMap;\n\n			void main() {\n\n				gl_FragColor = textureCube( envMap, vec3( flipEnvMap * vOutputDirection.x, vOutputDirection.yz ) );\n\n			}\n		", blending: 0, depthTest: false, depthWrite: false });
  }
  function Va() {
    return "\n\n		precision mediump float;\n		precision mediump int;\n\n		attribute float faceIndex;\n\n		varying vec3 vOutputDirection;\n\n		// RH coordinate system; PMREM face-indexing convention\n		vec3 getDirection( vec2 uv, float face ) {\n\n			uv = 2.0 * uv - 1.0;\n\n			vec3 direction = vec3( uv, 1.0 );\n\n			if ( face == 0.0 ) {\n\n				direction = direction.zyx; // ( 1, v, u ) pos x\n\n			} else if ( face == 1.0 ) {\n\n				direction = direction.xzy;\n				direction.xz *= -1.0; // ( -u, 1, -v ) pos y\n\n			} else if ( face == 2.0 ) {\n\n				direction.x *= -1.0; // ( -u, v, 1 ) pos z\n\n			} else if ( face == 3.0 ) {\n\n				direction = direction.zyx;\n				direction.xz *= -1.0; // ( -1, v, -u ) neg x\n\n			} else if ( face == 4.0 ) {\n\n				direction = direction.xzy;\n				direction.xy *= -1.0; // ( -u, -1, v ) neg y\n\n			} else if ( face == 5.0 ) {\n\n				direction.z *= -1.0; // ( u, v, -1 ) neg z\n\n			}\n\n			return direction;\n\n		}\n\n		void main() {\n\n			vOutputDirection = getDirection( uv, faceIndex );\n			gl_Position = vec4( position, 1.0 );\n\n		}\n	";
  }
  function ka(t2) {
    let e = /* @__PURE__ */ new WeakMap(), n = null;
    function i(t3) {
      const n2 = t3.target;
      n2.removeEventListener("dispose", i);
      const r = e.get(n2);
      void 0 !== r && (e.delete(n2), r.dispose());
    }
    return { get: function(r) {
      if (r && r.isTexture) {
        const s = r.mapping, a = s === ht || s === ut, o = s === lt || s === ct;
        if (a || o) {
          if (r.isRenderTargetTexture && true === r.needsPMREMUpdate) {
            r.needsPMREMUpdate = false;
            let i2 = e.get(r);
            return null === n && (n = new Oa(t2)), i2 = a ? n.fromEquirectangular(r, i2) : n.fromCubemap(r, i2), e.set(r, i2), i2.texture;
          }
          if (e.has(r)) return e.get(r).texture;
          {
            const s2 = r.image;
            if (a && s2 && s2.height > 0 || o && s2 && function(t3) {
              let e2 = 0;
              const n2 = 6;
              for (let i2 = 0; i2 < n2; i2++) void 0 !== t3[i2] && e2++;
              return e2 === n2;
            }(s2)) {
              null === n && (n = new Oa(t2));
              const s3 = a ? n.fromEquirectangular(r) : n.fromCubemap(r);
              return e.set(r, s3), r.addEventListener("dispose", i), s3.texture;
            }
            return null;
          }
        }
      }
      return r;
    }, dispose: function() {
      e = /* @__PURE__ */ new WeakMap(), null !== n && (n.dispose(), n = null);
    } };
  }
  function Ga(t2) {
    const e = {};
    function n(n2) {
      if (void 0 !== e[n2]) return e[n2];
      let i;
      switch (n2) {
        case "WEBGL_depth_texture":
          i = t2.getExtension("WEBGL_depth_texture") || t2.getExtension("MOZ_WEBGL_depth_texture") || t2.getExtension("WEBKIT_WEBGL_depth_texture");
          break;
        case "EXT_texture_filter_anisotropic":
          i = t2.getExtension("EXT_texture_filter_anisotropic") || t2.getExtension("MOZ_EXT_texture_filter_anisotropic") || t2.getExtension("WEBKIT_EXT_texture_filter_anisotropic");
          break;
        case "WEBGL_compressed_texture_s3tc":
          i = t2.getExtension("WEBGL_compressed_texture_s3tc") || t2.getExtension("MOZ_WEBGL_compressed_texture_s3tc") || t2.getExtension("WEBKIT_WEBGL_compressed_texture_s3tc");
          break;
        case "WEBGL_compressed_texture_pvrtc":
          i = t2.getExtension("WEBGL_compressed_texture_pvrtc") || t2.getExtension("WEBKIT_WEBGL_compressed_texture_pvrtc");
          break;
        default:
          i = t2.getExtension(n2);
      }
      return e[n2] = i, i;
    }
    return { has: function(t3) {
      return null !== n(t3);
    }, init: function(t3) {
      t3.isWebGL2 ? (n("EXT_color_buffer_float"), n("WEBGL_clip_cull_distance")) : (n("WEBGL_depth_texture"), n("OES_texture_float"), n("OES_texture_half_float"), n("OES_texture_half_float_linear"), n("OES_standard_derivatives"), n("OES_element_index_uint"), n("OES_vertex_array_object"), n("ANGLE_instanced_arrays")), n("OES_texture_float_linear"), n("EXT_color_buffer_half_float"), n("WEBGL_multisampled_render_to_texture");
    }, get: function(t3) {
      const e2 = n(t3);
      return null === e2 && console.warn("THREE.WebGLRenderer: " + t3 + " extension not supported."), e2;
    } };
  }
  function Wa(t2, e, n, i) {
    const r = {}, s = /* @__PURE__ */ new WeakMap();
    function a(t3) {
      const o2 = t3.target;
      null !== o2.index && e.remove(o2.index);
      for (const t4 in o2.attributes) e.remove(o2.attributes[t4]);
      for (const t4 in o2.morphAttributes) {
        const n2 = o2.morphAttributes[t4];
        for (let t5 = 0, i2 = n2.length; t5 < i2; t5++) e.remove(n2[t5]);
      }
      o2.removeEventListener("dispose", a), delete r[o2.id];
      const l2 = s.get(o2);
      l2 && (e.remove(l2), s.delete(o2)), i.releaseStatesOfGeometry(o2), true === o2.isInstancedBufferGeometry && delete o2._maxInstanceCount, n.memory.geometries--;
    }
    function o(t3) {
      const n2 = [], i2 = t3.index, r2 = t3.attributes.position;
      let a2 = 0;
      if (null !== i2) {
        const t4 = i2.array;
        a2 = i2.version;
        for (let e2 = 0, i3 = t4.length; e2 < i3; e2 += 3) {
          const i4 = t4[e2 + 0], r3 = t4[e2 + 1], s2 = t4[e2 + 2];
          n2.push(i4, r3, r3, s2, s2, i4);
        }
      } else {
        if (void 0 === r2) return;
        {
          const t4 = r2.array;
          a2 = r2.version;
          for (let e2 = 0, i3 = t4.length / 3 - 1; e2 < i3; e2 += 3) {
            const t5 = e2 + 0, i4 = e2 + 1, r3 = e2 + 2;
            n2.push(t5, i4, i4, r3, r3, t5);
          }
        }
      }
      const o2 = new (ii(n2) ? gs : ms)(n2, 1);
      o2.version = a2;
      const l2 = s.get(t3);
      l2 && e.remove(l2), s.set(t3, o2);
    }
    return { get: function(t3, e2) {
      return true === r[e2.id] || (e2.addEventListener("dispose", a), r[e2.id] = true, n.memory.geometries++), e2;
    }, update: function(n2) {
      const i2 = n2.attributes;
      for (const n3 in i2) e.update(i2[n3], t2.ARRAY_BUFFER);
      const r2 = n2.morphAttributes;
      for (const n3 in r2) {
        const i3 = r2[n3];
        for (let n4 = 0, r3 = i3.length; n4 < r3; n4++) e.update(i3[n4], t2.ARRAY_BUFFER);
      }
    }, getWireframeAttribute: function(t3) {
      const e2 = s.get(t3);
      if (e2) {
        const n2 = t3.index;
        null !== n2 && e2.version < n2.version && o(t3);
      } else o(t3);
      return s.get(t3);
    } };
  }
  function Xa(t2, e, n, i) {
    const r = i.isWebGL2;
    let s, a, o;
    this.setMode = function(t3) {
      s = t3;
    }, this.setIndex = function(t3) {
      a = t3.type, o = t3.bytesPerElement;
    }, this.render = function(e2, i2) {
      t2.drawElements(s, i2, a, e2 * o), n.update(i2, s, 1);
    }, this.renderInstances = function(i2, l2, c2) {
      if (0 === c2) return;
      let h2, u2;
      if (r) h2 = t2, u2 = "drawElementsInstanced";
      else if (h2 = e.get("ANGLE_instanced_arrays"), u2 = "drawElementsInstancedANGLE", null === h2) return void console.error("THREE.WebGLIndexedBufferRenderer: using THREE.InstancedBufferGeometry but hardware does not support extension ANGLE_instanced_arrays.");
      h2[u2](s, l2, a, i2 * o, c2), n.update(l2, s, c2);
    }, this.renderMultiDraw = function(t3, i2, r2) {
      if (0 === r2) return;
      const l2 = e.get("WEBGL_multi_draw");
      if (null === l2) for (let e2 = 0; e2 < r2; e2++) this.render(t3[e2] / o, i2[e2]);
      else {
        l2.multiDrawElementsWEBGL(s, i2, 0, a, t3, 0, r2);
        let e2 = 0;
        for (let t4 = 0; t4 < r2; t4++) e2 += i2[t4];
        n.update(e2, s, 1);
      }
    };
  }
  function ja(t2) {
    const e = { frame: 0, calls: 0, triangles: 0, points: 0, lines: 0 };
    return { memory: { geometries: 0, textures: 0 }, render: e, programs: null, autoReset: true, reset: function() {
      e.calls = 0, e.triangles = 0, e.points = 0, e.lines = 0;
    }, update: function(n, i, r) {
      switch (e.calls++, i) {
        case t2.TRIANGLES:
          e.triangles += r * (n / 3);
          break;
        case t2.LINES:
          e.lines += r * (n / 2);
          break;
        case t2.LINE_STRIP:
          e.lines += r * (n - 1);
          break;
        case t2.LINE_LOOP:
          e.lines += r * n;
          break;
        case t2.POINTS:
          e.points += r * n;
          break;
        default:
          console.error("THREE.WebGLInfo: Unknown draw mode:", i);
      }
    } };
  }
  function qa(t2, e) {
    return t2[0] - e[0];
  }
  function Ya(t2, e) {
    return Math.abs(e[1]) - Math.abs(t2[1]);
  }
  function Za(t2, e, n) {
    const i = {}, r = new Float32Array(8), s = /* @__PURE__ */ new WeakMap(), a = new Ei(), o = [];
    for (let t3 = 0; t3 < 8; t3++) o[t3] = [t3, 0];
    return { update: function(l2, c2, h2) {
      const u2 = l2.morphTargetInfluences;
      if (true === e.isWebGL2) {
        const d2 = c2.morphAttributes.position || c2.morphAttributes.normal || c2.morphAttributes.color, p2 = void 0 !== d2 ? d2.length : 0;
        let m = s.get(c2);
        if (void 0 === m || m.count !== p2) {
          let C = function() {
            A.dispose(), s.delete(c2), c2.removeEventListener("dispose", C);
          };
          void 0 !== m && m.texture.dispose();
          const _ = void 0 !== c2.morphAttributes.position, v = void 0 !== c2.morphAttributes.normal, x = void 0 !== c2.morphAttributes.color, y = c2.morphAttributes.position || [], M2 = c2.morphAttributes.normal || [], S = c2.morphAttributes.color || [];
          let b = 0;
          true === _ && (b = 1), true === v && (b = 2), true === x && (b = 3);
          let E = c2.attributes.position.count * b, T = 1;
          E > e.maxTextureSize && (T = Math.ceil(E / e.maxTextureSize), E = e.maxTextureSize);
          const w = new Float32Array(E * T * 4 * p2), A = new Ai(w, E, T, p2);
          A.type = It, A.needsUpdate = true;
          const R = 4 * b;
          for (let P2 = 0; P2 < p2; P2++) {
            const L2 = y[P2], I = M2[P2], U = S[P2], N = E * T * 4 * P2;
            for (let D = 0; D < L2.count; D++) {
              const O = D * R;
              true === _ && (a.fromBufferAttribute(L2, D), w[N + O + 0] = a.x, w[N + O + 1] = a.y, w[N + O + 2] = a.z, w[N + O + 3] = 0), true === v && (a.fromBufferAttribute(I, D), w[N + O + 4] = a.x, w[N + O + 5] = a.y, w[N + O + 6] = a.z, w[N + O + 7] = 0), true === x && (a.fromBufferAttribute(U, D), w[N + O + 8] = a.x, w[N + O + 9] = a.y, w[N + O + 10] = a.z, w[N + O + 11] = 4 === U.itemSize ? a.w : 1);
            }
          }
          m = { count: p2, texture: A, size: new ti(E, T) }, s.set(c2, m), c2.addEventListener("dispose", C);
        }
        let f = 0;
        for (let F = 0; F < u2.length; F++) f += u2[F];
        const g = c2.morphTargetsRelative ? 1 : 1 - f;
        h2.getUniforms().setValue(t2, "morphTargetBaseInfluence", g), h2.getUniforms().setValue(t2, "morphTargetInfluences", u2), h2.getUniforms().setValue(t2, "morphTargetsTexture", m.texture, n), h2.getUniforms().setValue(t2, "morphTargetsTextureSize", m.size);
      } else {
        const B = void 0 === u2 ? 0 : u2.length;
        let z = i[c2.id];
        if (void 0 === z || z.length !== B) {
          z = [];
          for (let W = 0; W < B; W++) z[W] = [W, 0];
          i[c2.id] = z;
        }
        for (let X = 0; X < B; X++) {
          const j = z[X];
          j[0] = X, j[1] = u2[X];
        }
        z.sort(Ya);
        for (let q = 0; q < 8; q++) q < B && z[q][1] ? (o[q][0] = z[q][0], o[q][1] = z[q][1]) : (o[q][0] = Number.MAX_SAFE_INTEGER, o[q][1] = 0);
        o.sort(qa);
        const H = c2.morphAttributes.position, V = c2.morphAttributes.normal;
        let k = 0;
        for (let Y = 0; Y < 8; Y++) {
          const Z2 = o[Y], J2 = Z2[0], K2 = Z2[1];
          J2 !== Number.MAX_SAFE_INTEGER && K2 ? (H && c2.getAttribute("morphTarget" + Y) !== H[J2] && c2.setAttribute("morphTarget" + Y, H[J2]), V && c2.getAttribute("morphNormal" + Y) !== V[J2] && c2.setAttribute("morphNormal" + Y, V[J2]), r[Y] = K2, k += K2) : (H && true === c2.hasAttribute("morphTarget" + Y) && c2.deleteAttribute("morphTarget" + Y), V && true === c2.hasAttribute("morphNormal" + Y) && c2.deleteAttribute("morphNormal" + Y), r[Y] = 0);
        }
        const G = c2.morphTargetsRelative ? 1 : 1 - k;
        h2.getUniforms().setValue(t2, "morphTargetBaseInfluence", G), h2.getUniforms().setValue(t2, "morphTargetInfluences", r);
      }
    } };
  }
  function Ja(t2, e, n, i) {
    let r = /* @__PURE__ */ new WeakMap();
    function s(t3) {
      const e2 = t3.target;
      e2.removeEventListener("dispose", s), n.remove(e2.instanceMatrix), null !== e2.instanceColor && n.remove(e2.instanceColor);
    }
    return { update: function(a) {
      const o = i.render.frame, l2 = a.geometry, c2 = e.get(a, l2);
      if (r.get(c2) !== o && (e.update(c2), r.set(c2, o)), a.isInstancedMesh && (false === a.hasEventListener("dispose", s) && a.addEventListener("dispose", s), r.get(a) !== o && (n.update(a.instanceMatrix, t2.ARRAY_BUFFER), null !== a.instanceColor && n.update(a.instanceColor, t2.ARRAY_BUFFER), r.set(a, o))), a.isSkinnedMesh) {
        const t3 = a.skeleton;
        r.get(t3) !== o && (t3.update(), r.set(t3, o));
      }
      return c2;
    }, dispose: function() {
      r = /* @__PURE__ */ new WeakMap();
    } };
  }
  var Ka = class extends bi {
    constructor(t2, e, n, i, r, s, a, o, l2, c2) {
      if ((c2 = void 0 !== c2 ? c2 : Vt) !== Vt && c2 !== kt) throw new Error("DepthTexture format must be either THREE.DepthFormat or THREE.DepthStencilFormat");
      void 0 === n && c2 === Vt && (n = Lt), void 0 === n && c2 === kt && (n = Ot), super(null, i, r, s, a, o, c2, n, l2), this.isDepthTexture = true, this.image = { width: t2, height: e }, this.magFilter = void 0 !== a ? a : gt, this.minFilter = void 0 !== o ? o : gt, this.flipY = false, this.generateMipmaps = false, this.compareFunction = null;
    }
    copy(t2) {
      return super.copy(t2), this.compareFunction = t2.compareFunction, this;
    }
    toJSON(t2) {
      const e = super.toJSON(t2);
      return null !== this.compareFunction && (e.compareFunction = this.compareFunction), e;
    }
  };
  var $a = new bi();
  var Qa = new Ka(1, 1);
  Qa.compareFunction = 515;
  var to = new Ai();
  var eo = new Ci();
  var no = new ia();
  var io = [];
  var ro = [];
  var so = new Float32Array(16);
  var ao = new Float32Array(9);
  var oo = new Float32Array(4);
  function lo(t2, e, n) {
    const i = t2[0];
    if (i <= 0 || i > 0) return t2;
    const r = e * n;
    let s = io[r];
    if (void 0 === s && (s = new Float32Array(r), io[r] = s), 0 !== e) {
      i.toArray(s, 0);
      for (let i2 = 1, r2 = 0; i2 !== e; ++i2) r2 += n, t2[i2].toArray(s, r2);
    }
    return s;
  }
  function co(t2, e) {
    if (t2.length !== e.length) return false;
    for (let n = 0, i = t2.length; n < i; n++) if (t2[n] !== e[n]) return false;
    return true;
  }
  function ho(t2, e) {
    for (let n = 0, i = e.length; n < i; n++) t2[n] = e[n];
  }
  function uo(t2, e) {
    let n = ro[e];
    void 0 === n && (n = new Int32Array(e), ro[e] = n);
    for (let i = 0; i !== e; ++i) n[i] = t2.allocateTextureUnit();
    return n;
  }
  function po(t2, e) {
    const n = this.cache;
    n[0] !== e && (t2.uniform1f(this.addr, e), n[0] = e);
  }
  function mo(t2, e) {
    const n = this.cache;
    if (void 0 !== e.x) n[0] === e.x && n[1] === e.y || (t2.uniform2f(this.addr, e.x, e.y), n[0] = e.x, n[1] = e.y);
    else {
      if (co(n, e)) return;
      t2.uniform2fv(this.addr, e), ho(n, e);
    }
  }
  function fo(t2, e) {
    const n = this.cache;
    if (void 0 !== e.x) n[0] === e.x && n[1] === e.y && n[2] === e.z || (t2.uniform3f(this.addr, e.x, e.y, e.z), n[0] = e.x, n[1] = e.y, n[2] = e.z);
    else if (void 0 !== e.r) n[0] === e.r && n[1] === e.g && n[2] === e.b || (t2.uniform3f(this.addr, e.r, e.g, e.b), n[0] = e.r, n[1] = e.g, n[2] = e.b);
    else {
      if (co(n, e)) return;
      t2.uniform3fv(this.addr, e), ho(n, e);
    }
  }
  function go(t2, e) {
    const n = this.cache;
    if (void 0 !== e.x) n[0] === e.x && n[1] === e.y && n[2] === e.z && n[3] === e.w || (t2.uniform4f(this.addr, e.x, e.y, e.z, e.w), n[0] = e.x, n[1] = e.y, n[2] = e.z, n[3] = e.w);
    else {
      if (co(n, e)) return;
      t2.uniform4fv(this.addr, e), ho(n, e);
    }
  }
  function _o(t2, e) {
    const n = this.cache, i = e.elements;
    if (void 0 === i) {
      if (co(n, e)) return;
      t2.uniformMatrix2fv(this.addr, false, e), ho(n, e);
    } else {
      if (co(n, i)) return;
      oo.set(i), t2.uniformMatrix2fv(this.addr, false, oo), ho(n, i);
    }
  }
  function vo(t2, e) {
    const n = this.cache, i = e.elements;
    if (void 0 === i) {
      if (co(n, e)) return;
      t2.uniformMatrix3fv(this.addr, false, e), ho(n, e);
    } else {
      if (co(n, i)) return;
      ao.set(i), t2.uniformMatrix3fv(this.addr, false, ao), ho(n, i);
    }
  }
  function xo(t2, e) {
    const n = this.cache, i = e.elements;
    if (void 0 === i) {
      if (co(n, e)) return;
      t2.uniformMatrix4fv(this.addr, false, e), ho(n, e);
    } else {
      if (co(n, i)) return;
      so.set(i), t2.uniformMatrix4fv(this.addr, false, so), ho(n, i);
    }
  }
  function yo(t2, e) {
    const n = this.cache;
    n[0] !== e && (t2.uniform1i(this.addr, e), n[0] = e);
  }
  function Mo(t2, e) {
    const n = this.cache;
    if (void 0 !== e.x) n[0] === e.x && n[1] === e.y || (t2.uniform2i(this.addr, e.x, e.y), n[0] = e.x, n[1] = e.y);
    else {
      if (co(n, e)) return;
      t2.uniform2iv(this.addr, e), ho(n, e);
    }
  }
  function So(t2, e) {
    const n = this.cache;
    if (void 0 !== e.x) n[0] === e.x && n[1] === e.y && n[2] === e.z || (t2.uniform3i(this.addr, e.x, e.y, e.z), n[0] = e.x, n[1] = e.y, n[2] = e.z);
    else {
      if (co(n, e)) return;
      t2.uniform3iv(this.addr, e), ho(n, e);
    }
  }
  function bo(t2, e) {
    const n = this.cache;
    if (void 0 !== e.x) n[0] === e.x && n[1] === e.y && n[2] === e.z && n[3] === e.w || (t2.uniform4i(this.addr, e.x, e.y, e.z, e.w), n[0] = e.x, n[1] = e.y, n[2] = e.z, n[3] = e.w);
    else {
      if (co(n, e)) return;
      t2.uniform4iv(this.addr, e), ho(n, e);
    }
  }
  function Eo(t2, e) {
    const n = this.cache;
    n[0] !== e && (t2.uniform1ui(this.addr, e), n[0] = e);
  }
  function To(t2, e) {
    const n = this.cache;
    if (void 0 !== e.x) n[0] === e.x && n[1] === e.y || (t2.uniform2ui(this.addr, e.x, e.y), n[0] = e.x, n[1] = e.y);
    else {
      if (co(n, e)) return;
      t2.uniform2uiv(this.addr, e), ho(n, e);
    }
  }
  function wo(t2, e) {
    const n = this.cache;
    if (void 0 !== e.x) n[0] === e.x && n[1] === e.y && n[2] === e.z || (t2.uniform3ui(this.addr, e.x, e.y, e.z), n[0] = e.x, n[1] = e.y, n[2] = e.z);
    else {
      if (co(n, e)) return;
      t2.uniform3uiv(this.addr, e), ho(n, e);
    }
  }
  function Ao(t2, e) {
    const n = this.cache;
    if (void 0 !== e.x) n[0] === e.x && n[1] === e.y && n[2] === e.z && n[3] === e.w || (t2.uniform4ui(this.addr, e.x, e.y, e.z, e.w), n[0] = e.x, n[1] = e.y, n[2] = e.z, n[3] = e.w);
    else {
      if (co(n, e)) return;
      t2.uniform4uiv(this.addr, e), ho(n, e);
    }
  }
  function Ro(t2, e, n) {
    const i = this.cache, r = n.allocateTextureUnit();
    i[0] !== r && (t2.uniform1i(this.addr, r), i[0] = r);
    const s = this.type === t2.SAMPLER_2D_SHADOW ? Qa : $a;
    n.setTexture2D(e || s, r);
  }
  function Co(t2, e, n) {
    const i = this.cache, r = n.allocateTextureUnit();
    i[0] !== r && (t2.uniform1i(this.addr, r), i[0] = r), n.setTexture3D(e || eo, r);
  }
  function Po(t2, e, n) {
    const i = this.cache, r = n.allocateTextureUnit();
    i[0] !== r && (t2.uniform1i(this.addr, r), i[0] = r), n.setTextureCube(e || no, r);
  }
  function Lo(t2, e, n) {
    const i = this.cache, r = n.allocateTextureUnit();
    i[0] !== r && (t2.uniform1i(this.addr, r), i[0] = r), n.setTexture2DArray(e || to, r);
  }
  function Io(t2, e) {
    t2.uniform1fv(this.addr, e);
  }
  function Uo(t2, e) {
    const n = lo(e, this.size, 2);
    t2.uniform2fv(this.addr, n);
  }
  function No(t2, e) {
    const n = lo(e, this.size, 3);
    t2.uniform3fv(this.addr, n);
  }
  function Do(t2, e) {
    const n = lo(e, this.size, 4);
    t2.uniform4fv(this.addr, n);
  }
  function Oo(t2, e) {
    const n = lo(e, this.size, 4);
    t2.uniformMatrix2fv(this.addr, false, n);
  }
  function Fo(t2, e) {
    const n = lo(e, this.size, 9);
    t2.uniformMatrix3fv(this.addr, false, n);
  }
  function Bo(t2, e) {
    const n = lo(e, this.size, 16);
    t2.uniformMatrix4fv(this.addr, false, n);
  }
  function zo(t2, e) {
    t2.uniform1iv(this.addr, e);
  }
  function Ho(t2, e) {
    t2.uniform2iv(this.addr, e);
  }
  function Vo(t2, e) {
    t2.uniform3iv(this.addr, e);
  }
  function ko(t2, e) {
    t2.uniform4iv(this.addr, e);
  }
  function Go(t2, e) {
    t2.uniform1uiv(this.addr, e);
  }
  function Wo(t2, e) {
    t2.uniform2uiv(this.addr, e);
  }
  function Xo(t2, e) {
    t2.uniform3uiv(this.addr, e);
  }
  function jo(t2, e) {
    t2.uniform4uiv(this.addr, e);
  }
  function qo(t2, e, n) {
    const i = this.cache, r = e.length, s = uo(n, r);
    co(i, s) || (t2.uniform1iv(this.addr, s), ho(i, s));
    for (let t3 = 0; t3 !== r; ++t3) n.setTexture2D(e[t3] || $a, s[t3]);
  }
  function Yo(t2, e, n) {
    const i = this.cache, r = e.length, s = uo(n, r);
    co(i, s) || (t2.uniform1iv(this.addr, s), ho(i, s));
    for (let t3 = 0; t3 !== r; ++t3) n.setTexture3D(e[t3] || eo, s[t3]);
  }
  function Zo(t2, e, n) {
    const i = this.cache, r = e.length, s = uo(n, r);
    co(i, s) || (t2.uniform1iv(this.addr, s), ho(i, s));
    for (let t3 = 0; t3 !== r; ++t3) n.setTextureCube(e[t3] || no, s[t3]);
  }
  function Jo(t2, e, n) {
    const i = this.cache, r = e.length, s = uo(n, r);
    co(i, s) || (t2.uniform1iv(this.addr, s), ho(i, s));
    for (let t3 = 0; t3 !== r; ++t3) n.setTexture2DArray(e[t3] || to, s[t3]);
  }
  var Ko = class {
    constructor(t2, e, n) {
      this.id = t2, this.addr = n, this.cache = [], this.type = e.type, this.setValue = function(t3) {
        switch (t3) {
          case 5126:
            return po;
          case 35664:
            return mo;
          case 35665:
            return fo;
          case 35666:
            return go;
          case 35674:
            return _o;
          case 35675:
            return vo;
          case 35676:
            return xo;
          case 5124:
          case 35670:
            return yo;
          case 35667:
          case 35671:
            return Mo;
          case 35668:
          case 35672:
            return So;
          case 35669:
          case 35673:
            return bo;
          case 5125:
            return Eo;
          case 36294:
            return To;
          case 36295:
            return wo;
          case 36296:
            return Ao;
          case 35678:
          case 36198:
          case 36298:
          case 36306:
          case 35682:
            return Ro;
          case 35679:
          case 36299:
          case 36307:
            return Co;
          case 35680:
          case 36300:
          case 36308:
          case 36293:
            return Po;
          case 36289:
          case 36303:
          case 36311:
          case 36292:
            return Lo;
        }
      }(e.type);
    }
  };
  var $o = class {
    constructor(t2, e, n) {
      this.id = t2, this.addr = n, this.cache = [], this.type = e.type, this.size = e.size, this.setValue = function(t3) {
        switch (t3) {
          case 5126:
            return Io;
          case 35664:
            return Uo;
          case 35665:
            return No;
          case 35666:
            return Do;
          case 35674:
            return Oo;
          case 35675:
            return Fo;
          case 35676:
            return Bo;
          case 5124:
          case 35670:
            return zo;
          case 35667:
          case 35671:
            return Ho;
          case 35668:
          case 35672:
            return Vo;
          case 35669:
          case 35673:
            return ko;
          case 5125:
            return Go;
          case 36294:
            return Wo;
          case 36295:
            return Xo;
          case 36296:
            return jo;
          case 35678:
          case 36198:
          case 36298:
          case 36306:
          case 35682:
            return qo;
          case 35679:
          case 36299:
          case 36307:
            return Yo;
          case 35680:
          case 36300:
          case 36308:
          case 36293:
            return Zo;
          case 36289:
          case 36303:
          case 36311:
          case 36292:
            return Jo;
        }
      }(e.type);
    }
  };
  var Qo = class {
    constructor(t2) {
      this.id = t2, this.seq = [], this.map = {};
    }
    setValue(t2, e, n) {
      const i = this.seq;
      for (let r = 0, s = i.length; r !== s; ++r) {
        const s2 = i[r];
        s2.setValue(t2, e[s2.id], n);
      }
    }
  };
  var tl = /(\w+)(\])?(\[|\.)?/g;
  function el(t2, e) {
    t2.seq.push(e), t2.map[e.id] = e;
  }
  function nl(t2, e, n) {
    const i = t2.name, r = i.length;
    for (tl.lastIndex = 0; ; ) {
      const s = tl.exec(i), a = tl.lastIndex;
      let o = s[1];
      const l2 = "]" === s[2], c2 = s[3];
      if (l2 && (o |= 0), void 0 === c2 || "[" === c2 && a + 2 === r) {
        el(n, void 0 === c2 ? new Ko(o, t2, e) : new $o(o, t2, e));
        break;
      }
      {
        let t3 = n.map[o];
        void 0 === t3 && (t3 = new Qo(o), el(n, t3)), n = t3;
      }
    }
  }
  var il = class {
    constructor(t2, e) {
      this.seq = [], this.map = {};
      const n = t2.getProgramParameter(e, t2.ACTIVE_UNIFORMS);
      for (let i = 0; i < n; ++i) {
        const n2 = t2.getActiveUniform(e, i);
        nl(n2, t2.getUniformLocation(e, n2.name), this);
      }
    }
    setValue(t2, e, n, i) {
      const r = this.map[e];
      void 0 !== r && r.setValue(t2, n, i);
    }
    setOptional(t2, e, n) {
      const i = e[n];
      void 0 !== i && this.setValue(t2, n, i);
    }
    static upload(t2, e, n, i) {
      for (let r = 0, s = e.length; r !== s; ++r) {
        const s2 = e[r], a = n[s2.id];
        false !== a.needsUpdate && s2.setValue(t2, a.value, i);
      }
    }
    static seqWithValue(t2, e) {
      const n = [];
      for (let i = 0, r = t2.length; i !== r; ++i) {
        const r2 = t2[i];
        r2.id in e && n.push(r2);
      }
      return n;
    }
  };
  function rl(t2, e, n) {
    const i = t2.createShader(e);
    return t2.shaderSource(i, n), t2.compileShader(i), i;
  }
  var sl = 37297;
  var al = 0;
  function ol(t2, e, n) {
    const i = t2.getShaderParameter(e, t2.COMPILE_STATUS), r = t2.getShaderInfoLog(e).trim();
    if (i && "" === r) return "";
    const s = /ERROR: 0:(\d+)/.exec(r);
    if (s) {
      const i2 = parseInt(s[1]);
      return n.toUpperCase() + "\n\n" + r + "\n\n" + function(t3, e2) {
        const n2 = t3.split("\n"), i3 = [], r2 = Math.max(e2 - 6, 0), s2 = Math.min(e2 + 6, n2.length);
        for (let t4 = r2; t4 < s2; t4++) {
          const r3 = t4 + 1;
          i3.push(`${r3 === e2 ? ">" : " "} ${r3}: ${n2[t4]}`);
        }
        return i3.join("\n");
      }(t2.getShaderSource(e), i2);
    }
    return r;
  }
  function ll(t2, e) {
    const n = function(t3) {
      const e2 = mi.getPrimaries(mi.workingColorSpace), n2 = mi.getPrimaries(t3);
      let i;
      switch (e2 === n2 ? i = "" : e2 === tn && n2 === Qe ? i = "LinearDisplayP3ToLinearSRGB" : e2 === Qe && n2 === tn && (i = "LinearSRGBToLinearDisplayP3"), t3) {
        case Ye:
        case Je:
          return [i, "LinearTransferOETF"];
        case qe:
        case Ze:
          return [i, "sRGBTransferOETF"];
        default:
          return console.warn("THREE.WebGLProgram: Unsupported color space:", t3), [i, "LinearTransferOETF"];
      }
    }(e);
    return `vec4 ${t2}( vec4 value ) { return ${n[0]}( ${n[1]}( value ) ); }`;
  }
  function cl(t2, e) {
    let n;
    switch (e) {
      case Q:
        n = "Linear";
        break;
      case tt:
        n = "Reinhard";
        break;
      case et:
        n = "OptimizedCineon";
        break;
      case nt:
        n = "ACESFilmic";
        break;
      case rt:
        n = "AgX";
        break;
      case it:
        n = "Custom";
        break;
      default:
        console.warn("THREE.WebGLProgram: Unsupported toneMapping:", e), n = "Linear";
    }
    return "vec3 " + t2 + "( vec3 color ) { return " + n + "ToneMapping( color ); }";
  }
  function hl(t2) {
    return "" !== t2;
  }
  function ul(t2, e) {
    const n = e.numSpotLightShadows + e.numSpotLightMaps - e.numSpotLightShadowsWithMaps;
    return t2.replace(/NUM_DIR_LIGHTS/g, e.numDirLights).replace(/NUM_SPOT_LIGHTS/g, e.numSpotLights).replace(/NUM_SPOT_LIGHT_MAPS/g, e.numSpotLightMaps).replace(/NUM_SPOT_LIGHT_COORDS/g, n).replace(/NUM_RECT_AREA_LIGHTS/g, e.numRectAreaLights).replace(/NUM_POINT_LIGHTS/g, e.numPointLights).replace(/NUM_HEMI_LIGHTS/g, e.numHemiLights).replace(/NUM_DIR_LIGHT_SHADOWS/g, e.numDirLightShadows).replace(/NUM_SPOT_LIGHT_SHADOWS_WITH_MAPS/g, e.numSpotLightShadowsWithMaps).replace(/NUM_SPOT_LIGHT_SHADOWS/g, e.numSpotLightShadows).replace(/NUM_POINT_LIGHT_SHADOWS/g, e.numPointLightShadows);
  }
  function dl(t2, e) {
    return t2.replace(/NUM_CLIPPING_PLANES/g, e.numClippingPlanes).replace(/UNION_CLIPPING_PLANES/g, e.numClippingPlanes - e.numClipIntersection);
  }
  var pl = /^[ \t]*#include +<([\w\d./]+)>/gm;
  function ml(t2) {
    return t2.replace(pl, gl);
  }
  var fl = /* @__PURE__ */ new Map([["encodings_fragment", "colorspace_fragment"], ["encodings_pars_fragment", "colorspace_pars_fragment"], ["output_fragment", "opaque_fragment"]]);
  function gl(t2, e) {
    let n = fa[e];
    if (void 0 === n) {
      const t3 = fl.get(e);
      if (void 0 === t3) throw new Error("Can not resolve #include <" + e + ">");
      n = fa[t3], console.warn('THREE.WebGLRenderer: Shader chunk "%s" has been deprecated. Use "%s" instead.', e, t3);
    }
    return ml(n);
  }
  var _l = /#pragma unroll_loop_start\s+for\s*\(\s*int\s+i\s*=\s*(\d+)\s*;\s*i\s*<\s*(\d+)\s*;\s*i\s*\+\+\s*\)\s*{([\s\S]+?)}\s+#pragma unroll_loop_end/g;
  function vl(t2) {
    return t2.replace(_l, xl);
  }
  function xl(t2, e, n, i) {
    let r = "";
    for (let t3 = parseInt(e); t3 < parseInt(n); t3++) r += i.replace(/\[\s*i\s*\]/g, "[ " + t3 + " ]").replace(/UNROLLED_LOOP_INDEX/g, t3);
    return r;
  }
  function yl(t2) {
    let e = "precision " + t2.precision + " float;\nprecision " + t2.precision + " int;";
    return "highp" === t2.precision ? e += "\n#define HIGH_PRECISION" : "mediump" === t2.precision ? e += "\n#define MEDIUM_PRECISION" : "lowp" === t2.precision && (e += "\n#define LOW_PRECISION"), e;
  }
  function Ml(t2, e, n, i) {
    const r = t2.getContext(), s = n.defines;
    let a = n.vertexShader, o = n.fragmentShader;
    const u2 = function(t3) {
      let e2 = "SHADOWMAP_TYPE_BASIC";
      return t3.shadowMapType === l ? e2 = "SHADOWMAP_TYPE_PCF" : t3.shadowMapType === c ? e2 = "SHADOWMAP_TYPE_PCF_SOFT" : t3.shadowMapType === h && (e2 = "SHADOWMAP_TYPE_VSM"), e2;
    }(n), d2 = function(t3) {
      let e2 = "ENVMAP_TYPE_CUBE";
      if (t3.envMap) switch (t3.envMapMode) {
        case lt:
        case ct:
          e2 = "ENVMAP_TYPE_CUBE";
          break;
        case dt:
          e2 = "ENVMAP_TYPE_CUBE_UV";
      }
      return e2;
    }(n), p2 = function(t3) {
      let e2 = "ENVMAP_MODE_REFLECTION";
      t3.envMap && t3.envMapMode === ct && (e2 = "ENVMAP_MODE_REFRACTION");
      return e2;
    }(n), m = function(t3) {
      let e2 = "ENVMAP_BLENDING_NONE";
      if (t3.envMap) switch (t3.combine) {
        case Z:
          e2 = "ENVMAP_BLENDING_MULTIPLY";
          break;
        case J:
          e2 = "ENVMAP_BLENDING_MIX";
          break;
        case K:
          e2 = "ENVMAP_BLENDING_ADD";
      }
      return e2;
    }(n), f = function(t3) {
      const e2 = t3.envMapCubeUVHeight;
      if (null === e2) return null;
      const n2 = Math.log2(e2) - 2, i2 = 1 / e2;
      return { texelWidth: 1 / (3 * Math.max(Math.pow(2, n2), 112)), texelHeight: i2, maxMip: n2 };
    }(n), g = n.isWebGL2 ? "" : function(t3) {
      return [t3.extensionDerivatives || t3.envMapCubeUVHeight || t3.bumpMap || t3.normalMapTangentSpace || t3.clearcoatNormalMap || t3.flatShading || "physical" === t3.shaderID ? "#extension GL_OES_standard_derivatives : enable" : "", (t3.extensionFragDepth || t3.logarithmicDepthBuffer) && t3.rendererExtensionFragDepth ? "#extension GL_EXT_frag_depth : enable" : "", t3.extensionDrawBuffers && t3.rendererExtensionDrawBuffers ? "#extension GL_EXT_draw_buffers : require" : "", (t3.extensionShaderTextureLOD || t3.envMap || t3.transmission) && t3.rendererExtensionShaderTextureLod ? "#extension GL_EXT_shader_texture_lod : enable" : ""].filter(hl).join("\n");
    }(n), _ = function(t3) {
      return [t3.extensionClipCullDistance ? "#extension GL_ANGLE_clip_cull_distance : require" : ""].filter(hl).join("\n");
    }(n), v = function(t3) {
      const e2 = [];
      for (const n2 in t3) {
        const i2 = t3[n2];
        false !== i2 && e2.push("#define " + n2 + " " + i2);
      }
      return e2.join("\n");
    }(s), x = r.createProgram();
    let y, M2, S = n.glslVersion ? "#version " + n.glslVersion + "\n" : "";
    n.isRawShaderMaterial ? (y = ["#define SHADER_TYPE " + n.shaderType, "#define SHADER_NAME " + n.shaderName, v].filter(hl).join("\n"), y.length > 0 && (y += "\n"), M2 = [g, "#define SHADER_TYPE " + n.shaderType, "#define SHADER_NAME " + n.shaderName, v].filter(hl).join("\n"), M2.length > 0 && (M2 += "\n")) : (y = [yl(n), "#define SHADER_TYPE " + n.shaderType, "#define SHADER_NAME " + n.shaderName, v, n.extensionClipCullDistance ? "#define USE_CLIP_DISTANCE" : "", n.batching ? "#define USE_BATCHING" : "", n.instancing ? "#define USE_INSTANCING" : "", n.instancingColor ? "#define USE_INSTANCING_COLOR" : "", n.useFog && n.fog ? "#define USE_FOG" : "", n.useFog && n.fogExp2 ? "#define FOG_EXP2" : "", n.map ? "#define USE_MAP" : "", n.envMap ? "#define USE_ENVMAP" : "", n.envMap ? "#define " + p2 : "", n.lightMap ? "#define USE_LIGHTMAP" : "", n.aoMap ? "#define USE_AOMAP" : "", n.bumpMap ? "#define USE_BUMPMAP" : "", n.normalMap ? "#define USE_NORMALMAP" : "", n.normalMapObjectSpace ? "#define USE_NORMALMAP_OBJECTSPACE" : "", n.normalMapTangentSpace ? "#define USE_NORMALMAP_TANGENTSPACE" : "", n.displacementMap ? "#define USE_DISPLACEMENTMAP" : "", n.emissiveMap ? "#define USE_EMISSIVEMAP" : "", n.anisotropy ? "#define USE_ANISOTROPY" : "", n.anisotropyMap ? "#define USE_ANISOTROPYMAP" : "", n.clearcoatMap ? "#define USE_CLEARCOATMAP" : "", n.clearcoatRoughnessMap ? "#define USE_CLEARCOAT_ROUGHNESSMAP" : "", n.clearcoatNormalMap ? "#define USE_CLEARCOAT_NORMALMAP" : "", n.iridescenceMap ? "#define USE_IRIDESCENCEMAP" : "", n.iridescenceThicknessMap ? "#define USE_IRIDESCENCE_THICKNESSMAP" : "", n.specularMap ? "#define USE_SPECULARMAP" : "", n.specularColorMap ? "#define USE_SPECULAR_COLORMAP" : "", n.specularIntensityMap ? "#define USE_SPECULAR_INTENSITYMAP" : "", n.roughnessMap ? "#define USE_ROUGHNESSMAP" : "", n.metalnessMap ? "#define USE_METALNESSMAP" : "", n.alphaMap ? "#define USE_ALPHAMAP" : "", n.alphaHash ? "#define USE_ALPHAHASH" : "", n.transmission ? "#define USE_TRANSMISSION" : "", n.transmissionMap ? "#define USE_TRANSMISSIONMAP" : "", n.thicknessMap ? "#define USE_THICKNESSMAP" : "", n.sheenColorMap ? "#define USE_SHEEN_COLORMAP" : "", n.sheenRoughnessMap ? "#define USE_SHEEN_ROUGHNESSMAP" : "", n.mapUv ? "#define MAP_UV " + n.mapUv : "", n.alphaMapUv ? "#define ALPHAMAP_UV " + n.alphaMapUv : "", n.lightMapUv ? "#define LIGHTMAP_UV " + n.lightMapUv : "", n.aoMapUv ? "#define AOMAP_UV " + n.aoMapUv : "", n.emissiveMapUv ? "#define EMISSIVEMAP_UV " + n.emissiveMapUv : "", n.bumpMapUv ? "#define BUMPMAP_UV " + n.bumpMapUv : "", n.normalMapUv ? "#define NORMALMAP_UV " + n.normalMapUv : "", n.displacementMapUv ? "#define DISPLACEMENTMAP_UV " + n.displacementMapUv : "", n.metalnessMapUv ? "#define METALNESSMAP_UV " + n.metalnessMapUv : "", n.roughnessMapUv ? "#define ROUGHNESSMAP_UV " + n.roughnessMapUv : "", n.anisotropyMapUv ? "#define ANISOTROPYMAP_UV " + n.anisotropyMapUv : "", n.clearcoatMapUv ? "#define CLEARCOATMAP_UV " + n.clearcoatMapUv : "", n.clearcoatNormalMapUv ? "#define CLEARCOAT_NORMALMAP_UV " + n.clearcoatNormalMapUv : "", n.clearcoatRoughnessMapUv ? "#define CLEARCOAT_ROUGHNESSMAP_UV " + n.clearcoatRoughnessMapUv : "", n.iridescenceMapUv ? "#define IRIDESCENCEMAP_UV " + n.iridescenceMapUv : "", n.iridescenceThicknessMapUv ? "#define IRIDESCENCE_THICKNESSMAP_UV " + n.iridescenceThicknessMapUv : "", n.sheenColorMapUv ? "#define SHEEN_COLORMAP_UV " + n.sheenColorMapUv : "", n.sheenRoughnessMapUv ? "#define SHEEN_ROUGHNESSMAP_UV " + n.sheenRoughnessMapUv : "", n.specularMapUv ? "#define SPECULARMAP_UV " + n.specularMapUv : "", n.specularColorMapUv ? "#define SPECULAR_COLORMAP_UV " + n.specularColorMapUv : "", n.specularIntensityMapUv ? "#define SPECULAR_INTENSITYMAP_UV " + n.specularIntensityMapUv : "", n.transmissionMapUv ? "#define TRANSMISSIONMAP_UV " + n.transmissionMapUv : "", n.thicknessMapUv ? "#define THICKNESSMAP_UV " + n.thicknessMapUv : "", n.vertexTangents && false === n.flatShading ? "#define USE_TANGENT" : "", n.vertexColors ? "#define USE_COLOR" : "", n.vertexAlphas ? "#define USE_COLOR_ALPHA" : "", n.vertexUv1s ? "#define USE_UV1" : "", n.vertexUv2s ? "#define USE_UV2" : "", n.vertexUv3s ? "#define USE_UV3" : "", n.pointsUvs ? "#define USE_POINTS_UV" : "", n.flatShading ? "#define FLAT_SHADED" : "", n.skinning ? "#define USE_SKINNING" : "", n.morphTargets ? "#define USE_MORPHTARGETS" : "", n.morphNormals && false === n.flatShading ? "#define USE_MORPHNORMALS" : "", n.morphColors && n.isWebGL2 ? "#define USE_MORPHCOLORS" : "", n.morphTargetsCount > 0 && n.isWebGL2 ? "#define MORPHTARGETS_TEXTURE" : "", n.morphTargetsCount > 0 && n.isWebGL2 ? "#define MORPHTARGETS_TEXTURE_STRIDE " + n.morphTextureStride : "", n.morphTargetsCount > 0 && n.isWebGL2 ? "#define MORPHTARGETS_COUNT " + n.morphTargetsCount : "", n.doubleSided ? "#define DOUBLE_SIDED" : "", n.flipSided ? "#define FLIP_SIDED" : "", n.shadowMapEnabled ? "#define USE_SHADOWMAP" : "", n.shadowMapEnabled ? "#define " + u2 : "", n.sizeAttenuation ? "#define USE_SIZEATTENUATION" : "", n.numLightProbes > 0 ? "#define USE_LIGHT_PROBES" : "", n.useLegacyLights ? "#define LEGACY_LIGHTS" : "", n.logarithmicDepthBuffer ? "#define USE_LOGDEPTHBUF" : "", n.logarithmicDepthBuffer && n.rendererExtensionFragDepth ? "#define USE_LOGDEPTHBUF_EXT" : "", "uniform mat4 modelMatrix;", "uniform mat4 modelViewMatrix;", "uniform mat4 projectionMatrix;", "uniform mat4 viewMatrix;", "uniform mat3 normalMatrix;", "uniform vec3 cameraPosition;", "uniform bool isOrthographic;", "#ifdef USE_INSTANCING", "	attribute mat4 instanceMatrix;", "#endif", "#ifdef USE_INSTANCING_COLOR", "	attribute vec3 instanceColor;", "#endif", "attribute vec3 position;", "attribute vec3 normal;", "attribute vec2 uv;", "#ifdef USE_UV1", "	attribute vec2 uv1;", "#endif", "#ifdef USE_UV2", "	attribute vec2 uv2;", "#endif", "#ifdef USE_UV3", "	attribute vec2 uv3;", "#endif", "#ifdef USE_TANGENT", "	attribute vec4 tangent;", "#endif", "#if defined( USE_COLOR_ALPHA )", "	attribute vec4 color;", "#elif defined( USE_COLOR )", "	attribute vec3 color;", "#endif", "#if ( defined( USE_MORPHTARGETS ) && ! defined( MORPHTARGETS_TEXTURE ) )", "	attribute vec3 morphTarget0;", "	attribute vec3 morphTarget1;", "	attribute vec3 morphTarget2;", "	attribute vec3 morphTarget3;", "	#ifdef USE_MORPHNORMALS", "		attribute vec3 morphNormal0;", "		attribute vec3 morphNormal1;", "		attribute vec3 morphNormal2;", "		attribute vec3 morphNormal3;", "	#else", "		attribute vec3 morphTarget4;", "		attribute vec3 morphTarget5;", "		attribute vec3 morphTarget6;", "		attribute vec3 morphTarget7;", "	#endif", "#endif", "#ifdef USE_SKINNING", "	attribute vec4 skinIndex;", "	attribute vec4 skinWeight;", "#endif", "\n"].filter(hl).join("\n"), M2 = [g, yl(n), "#define SHADER_TYPE " + n.shaderType, "#define SHADER_NAME " + n.shaderName, v, n.useFog && n.fog ? "#define USE_FOG" : "", n.useFog && n.fogExp2 ? "#define FOG_EXP2" : "", n.map ? "#define USE_MAP" : "", n.matcap ? "#define USE_MATCAP" : "", n.envMap ? "#define USE_ENVMAP" : "", n.envMap ? "#define " + d2 : "", n.envMap ? "#define " + p2 : "", n.envMap ? "#define " + m : "", f ? "#define CUBEUV_TEXEL_WIDTH " + f.texelWidth : "", f ? "#define CUBEUV_TEXEL_HEIGHT " + f.texelHeight : "", f ? "#define CUBEUV_MAX_MIP " + f.maxMip + ".0" : "", n.lightMap ? "#define USE_LIGHTMAP" : "", n.aoMap ? "#define USE_AOMAP" : "", n.bumpMap ? "#define USE_BUMPMAP" : "", n.normalMap ? "#define USE_NORMALMAP" : "", n.normalMapObjectSpace ? "#define USE_NORMALMAP_OBJECTSPACE" : "", n.normalMapTangentSpace ? "#define USE_NORMALMAP_TANGENTSPACE" : "", n.emissiveMap ? "#define USE_EMISSIVEMAP" : "", n.anisotropy ? "#define USE_ANISOTROPY" : "", n.anisotropyMap ? "#define USE_ANISOTROPYMAP" : "", n.clearcoat ? "#define USE_CLEARCOAT" : "", n.clearcoatMap ? "#define USE_CLEARCOATMAP" : "", n.clearcoatRoughnessMap ? "#define USE_CLEARCOAT_ROUGHNESSMAP" : "", n.clearcoatNormalMap ? "#define USE_CLEARCOAT_NORMALMAP" : "", n.iridescence ? "#define USE_IRIDESCENCE" : "", n.iridescenceMap ? "#define USE_IRIDESCENCEMAP" : "", n.iridescenceThicknessMap ? "#define USE_IRIDESCENCE_THICKNESSMAP" : "", n.specularMap ? "#define USE_SPECULARMAP" : "", n.specularColorMap ? "#define USE_SPECULAR_COLORMAP" : "", n.specularIntensityMap ? "#define USE_SPECULAR_INTENSITYMAP" : "", n.roughnessMap ? "#define USE_ROUGHNESSMAP" : "", n.metalnessMap ? "#define USE_METALNESSMAP" : "", n.alphaMap ? "#define USE_ALPHAMAP" : "", n.alphaTest ? "#define USE_ALPHATEST" : "", n.alphaHash ? "#define USE_ALPHAHASH" : "", n.sheen ? "#define USE_SHEEN" : "", n.sheenColorMap ? "#define USE_SHEEN_COLORMAP" : "", n.sheenRoughnessMap ? "#define USE_SHEEN_ROUGHNESSMAP" : "", n.transmission ? "#define USE_TRANSMISSION" : "", n.transmissionMap ? "#define USE_TRANSMISSIONMAP" : "", n.thicknessMap ? "#define USE_THICKNESSMAP" : "", n.vertexTangents && false === n.flatShading ? "#define USE_TANGENT" : "", n.vertexColors || n.instancingColor ? "#define USE_COLOR" : "", n.vertexAlphas ? "#define USE_COLOR_ALPHA" : "", n.vertexUv1s ? "#define USE_UV1" : "", n.vertexUv2s ? "#define USE_UV2" : "", n.vertexUv3s ? "#define USE_UV3" : "", n.pointsUvs ? "#define USE_POINTS_UV" : "", n.gradientMap ? "#define USE_GRADIENTMAP" : "", n.flatShading ? "#define FLAT_SHADED" : "", n.doubleSided ? "#define DOUBLE_SIDED" : "", n.flipSided ? "#define FLIP_SIDED" : "", n.shadowMapEnabled ? "#define USE_SHADOWMAP" : "", n.shadowMapEnabled ? "#define " + u2 : "", n.premultipliedAlpha ? "#define PREMULTIPLIED_ALPHA" : "", n.numLightProbes > 0 ? "#define USE_LIGHT_PROBES" : "", n.useLegacyLights ? "#define LEGACY_LIGHTS" : "", n.decodeVideoTexture ? "#define DECODE_VIDEO_TEXTURE" : "", n.logarithmicDepthBuffer ? "#define USE_LOGDEPTHBUF" : "", n.logarithmicDepthBuffer && n.rendererExtensionFragDepth ? "#define USE_LOGDEPTHBUF_EXT" : "", "uniform mat4 viewMatrix;", "uniform vec3 cameraPosition;", "uniform bool isOrthographic;", n.toneMapping !== $ ? "#define TONE_MAPPING" : "", n.toneMapping !== $ ? fa.tonemapping_pars_fragment : "", n.toneMapping !== $ ? cl("toneMapping", n.toneMapping) : "", n.dithering ? "#define DITHERING" : "", n.opaque ? "#define OPAQUE" : "", fa.colorspace_pars_fragment, ll("linearToOutputTexel", n.outputColorSpace), n.useDepthPacking ? "#define DEPTH_PACKING " + n.depthPacking : "", "\n"].filter(hl).join("\n")), a = ml(a), a = ul(a, n), a = dl(a, n), o = ml(o), o = ul(o, n), o = dl(o, n), a = vl(a), o = vl(o), n.isWebGL2 && true !== n.isRawShaderMaterial && (S = "#version 300 es\n", y = [_, "precision mediump sampler2DArray;", "#define attribute in", "#define varying out", "#define texture2D texture"].join("\n") + "\n" + y, M2 = ["precision mediump sampler2DArray;", "#define varying in", n.glslVersion === On ? "" : "layout(location = 0) out highp vec4 pc_fragColor;", n.glslVersion === On ? "" : "#define gl_FragColor pc_fragColor", "#define gl_FragDepthEXT gl_FragDepth", "#define texture2D texture", "#define textureCube texture", "#define texture2DProj textureProj", "#define texture2DLodEXT textureLod", "#define texture2DProjLodEXT textureProjLod", "#define textureCubeLodEXT textureLod", "#define texture2DGradEXT textureGrad", "#define texture2DProjGradEXT textureProjGrad", "#define textureCubeGradEXT textureGrad"].join("\n") + "\n" + M2);
    const b = S + y + a, E = S + M2 + o, T = rl(r, r.VERTEX_SHADER, b), w = rl(r, r.FRAGMENT_SHADER, E);
    function A(e2) {
      if (t2.debug.checkShaderErrors) {
        const n2 = r.getProgramInfoLog(x).trim(), i2 = r.getShaderInfoLog(T).trim(), s2 = r.getShaderInfoLog(w).trim();
        let a2 = true, o2 = true;
        if (false === r.getProgramParameter(x, r.LINK_STATUS)) if (a2 = false, "function" == typeof t2.debug.onShaderError) t2.debug.onShaderError(r, x, T, w);
        else {
          const t3 = ol(r, T, "vertex"), e3 = ol(r, w, "fragment");
          console.error("THREE.WebGLProgram: Shader Error " + r.getError() + " - VALIDATE_STATUS " + r.getProgramParameter(x, r.VALIDATE_STATUS) + "\n\nProgram Info Log: " + n2 + "\n" + t3 + "\n" + e3);
        }
        else "" !== n2 ? console.warn("THREE.WebGLProgram: Program Info Log:", n2) : "" !== i2 && "" !== s2 || (o2 = false);
        o2 && (e2.diagnostics = { runnable: a2, programLog: n2, vertexShader: { log: i2, prefix: y }, fragmentShader: { log: s2, prefix: M2 } });
      }
      r.deleteShader(T), r.deleteShader(w), R = new il(r, x), C = function(t3, e3) {
        const n2 = {}, i2 = t3.getProgramParameter(e3, t3.ACTIVE_ATTRIBUTES);
        for (let r2 = 0; r2 < i2; r2++) {
          const i3 = t3.getActiveAttrib(e3, r2), s2 = i3.name;
          let a2 = 1;
          i3.type === t3.FLOAT_MAT2 && (a2 = 2), i3.type === t3.FLOAT_MAT3 && (a2 = 3), i3.type === t3.FLOAT_MAT4 && (a2 = 4), n2[s2] = { type: i3.type, location: t3.getAttribLocation(e3, s2), locationSize: a2 };
        }
        return n2;
      }(r, x);
    }
    let R, C;
    r.attachShader(x, T), r.attachShader(x, w), void 0 !== n.index0AttributeName ? r.bindAttribLocation(x, 0, n.index0AttributeName) : true === n.morphTargets && r.bindAttribLocation(x, 0, "position"), r.linkProgram(x), this.getUniforms = function() {
      return void 0 === R && A(this), R;
    }, this.getAttributes = function() {
      return void 0 === C && A(this), C;
    };
    let P2 = false === n.rendererExtensionParallelShaderCompile;
    return this.isReady = function() {
      return false === P2 && (P2 = r.getProgramParameter(x, sl)), P2;
    }, this.destroy = function() {
      i.releaseStatesOfProgram(this), r.deleteProgram(x), this.program = void 0;
    }, this.type = n.shaderType, this.name = n.shaderName, this.id = al++, this.cacheKey = e, this.usedTimes = 1, this.program = x, this.vertexShader = T, this.fragmentShader = w, this;
  }
  var Sl = 0;
  var bl = class {
    constructor() {
      this.shaderCache = /* @__PURE__ */ new Map(), this.materialCache = /* @__PURE__ */ new Map();
    }
    update(t2) {
      const e = t2.vertexShader, n = t2.fragmentShader, i = this._getShaderStage(e), r = this._getShaderStage(n), s = this._getShaderCacheForMaterial(t2);
      return false === s.has(i) && (s.add(i), i.usedTimes++), false === s.has(r) && (s.add(r), r.usedTimes++), this;
    }
    remove(t2) {
      const e = this.materialCache.get(t2);
      for (const t3 of e) t3.usedTimes--, 0 === t3.usedTimes && this.shaderCache.delete(t3.code);
      return this.materialCache.delete(t2), this;
    }
    getVertexShaderID(t2) {
      return this._getShaderStage(t2.vertexShader).id;
    }
    getFragmentShaderID(t2) {
      return this._getShaderStage(t2.fragmentShader).id;
    }
    dispose() {
      this.shaderCache.clear(), this.materialCache.clear();
    }
    _getShaderCacheForMaterial(t2) {
      const e = this.materialCache;
      let n = e.get(t2);
      return void 0 === n && (n = /* @__PURE__ */ new Set(), e.set(t2, n)), n;
    }
    _getShaderStage(t2) {
      const e = this.shaderCache;
      let n = e.get(t2);
      return void 0 === n && (n = new El(t2), e.set(t2, n)), n;
    }
  };
  var El = class {
    constructor(t2) {
      this.id = Sl++, this.code = t2, this.usedTimes = 0;
    }
  };
  function Tl(t2, e, n, i, r, s, a) {
    const o = new yr(), l2 = new bl(), c2 = [], h2 = r.isWebGL2, u2 = r.logarithmicDepthBuffer, p2 = r.vertexTextures;
    let m = r.precision;
    const f = { MeshDepthMaterial: "depth", MeshDistanceMaterial: "distanceRGBA", MeshNormalMaterial: "normal", MeshBasicMaterial: "basic", MeshLambertMaterial: "lambert", MeshPhongMaterial: "phong", MeshToonMaterial: "toon", MeshStandardMaterial: "physical", MeshPhysicalMaterial: "physical", MeshMatcapMaterial: "matcap", LineBasicMaterial: "basic", LineDashedMaterial: "dashed", PointsMaterial: "points", ShadowMaterial: "shadow", SpriteMaterial: "sprite" };
    function g(t3) {
      return 0 === t3 ? "uv" : `uv${t3}`;
    }
    return { getParameters: function(s2, o2, c3, _, v) {
      const x = _.fog, y = v.geometry, M2 = s2.isMeshStandardMaterial ? _.environment : null, S = (s2.isMeshStandardMaterial ? n : e).get(s2.envMap || M2), b = S && S.mapping === dt ? S.image.height : null, E = f[s2.type];
      null !== s2.precision && (m = r.getMaxPrecision(s2.precision), m !== s2.precision && console.warn("THREE.WebGLProgram.getParameters:", s2.precision, "not supported, using", m, "instead."));
      const T = y.morphAttributes.position || y.morphAttributes.normal || y.morphAttributes.color, w = void 0 !== T ? T.length : 0;
      let A, R, C, P2, L2 = 0;
      if (void 0 !== y.morphAttributes.position && (L2 = 1), void 0 !== y.morphAttributes.normal && (L2 = 2), void 0 !== y.morphAttributes.color && (L2 = 3), E) {
        const t3 = _a[E];
        A = t3.vertexShader, R = t3.fragmentShader;
      } else A = s2.vertexShader, R = s2.fragmentShader, l2.update(s2), C = l2.getVertexShaderID(s2), P2 = l2.getFragmentShaderID(s2);
      const I = t2.getRenderTarget(), U = true === v.isInstancedMesh, N = true === v.isBatchedMesh, D = !!s2.map, O = !!s2.matcap, F = !!S, B = !!s2.aoMap, z = !!s2.lightMap, H = !!s2.bumpMap, V = !!s2.normalMap, k = !!s2.displacementMap, G = !!s2.emissiveMap, W = !!s2.metalnessMap, X = !!s2.roughnessMap, j = s2.anisotropy > 0, q = s2.clearcoat > 0, Y = s2.iridescence > 0, Z2 = s2.sheen > 0, J2 = s2.transmission > 0, K2 = j && !!s2.anisotropyMap, Q2 = q && !!s2.clearcoatMap, tt2 = q && !!s2.clearcoatNormalMap, et2 = q && !!s2.clearcoatRoughnessMap, nt2 = Y && !!s2.iridescenceMap, it2 = Y && !!s2.iridescenceThicknessMap, rt2 = Z2 && !!s2.sheenColorMap, st = Z2 && !!s2.sheenRoughnessMap, at = !!s2.specularMap, ot2 = !!s2.specularColorMap, lt2 = !!s2.specularIntensityMap, ct2 = J2 && !!s2.transmissionMap, ht2 = J2 && !!s2.thicknessMap, ut2 = !!s2.gradientMap, pt2 = !!s2.alphaMap, mt2 = s2.alphaTest > 0, ft2 = !!s2.alphaHash, gt2 = !!s2.extensions, _t2 = !!y.attributes.uv1, vt = !!y.attributes.uv2, xt2 = !!y.attributes.uv3;
      let yt = $;
      return s2.toneMapped && (null !== I && true !== I.isXRRenderTarget || (yt = t2.toneMapping)), { isWebGL2: h2, shaderID: E, shaderType: s2.type, shaderName: s2.name, vertexShader: A, fragmentShader: R, defines: s2.defines, customVertexShaderID: C, customFragmentShaderID: P2, isRawShaderMaterial: true === s2.isRawShaderMaterial, glslVersion: s2.glslVersion, precision: m, batching: N, instancing: U, instancingColor: U && null !== v.instanceColor, supportsVertexTextures: p2, outputColorSpace: null === I ? t2.outputColorSpace : true === I.isXRRenderTarget ? I.texture.colorSpace : Ye, map: D, matcap: O, envMap: F, envMapMode: F && S.mapping, envMapCubeUVHeight: b, aoMap: B, lightMap: z, bumpMap: H, normalMap: V, displacementMap: p2 && k, emissiveMap: G, normalMapObjectSpace: V && 1 === s2.normalMapType, normalMapTangentSpace: V && 0 === s2.normalMapType, metalnessMap: W, roughnessMap: X, anisotropy: j, anisotropyMap: K2, clearcoat: q, clearcoatMap: Q2, clearcoatNormalMap: tt2, clearcoatRoughnessMap: et2, iridescence: Y, iridescenceMap: nt2, iridescenceThicknessMap: it2, sheen: Z2, sheenColorMap: rt2, sheenRoughnessMap: st, specularMap: at, specularColorMap: ot2, specularIntensityMap: lt2, transmission: J2, transmissionMap: ct2, thicknessMap: ht2, gradientMap: ut2, opaque: false === s2.transparent && 1 === s2.blending, alphaMap: pt2, alphaTest: mt2, alphaHash: ft2, combine: s2.combine, mapUv: D && g(s2.map.channel), aoMapUv: B && g(s2.aoMap.channel), lightMapUv: z && g(s2.lightMap.channel), bumpMapUv: H && g(s2.bumpMap.channel), normalMapUv: V && g(s2.normalMap.channel), displacementMapUv: k && g(s2.displacementMap.channel), emissiveMapUv: G && g(s2.emissiveMap.channel), metalnessMapUv: W && g(s2.metalnessMap.channel), roughnessMapUv: X && g(s2.roughnessMap.channel), anisotropyMapUv: K2 && g(s2.anisotropyMap.channel), clearcoatMapUv: Q2 && g(s2.clearcoatMap.channel), clearcoatNormalMapUv: tt2 && g(s2.clearcoatNormalMap.channel), clearcoatRoughnessMapUv: et2 && g(s2.clearcoatRoughnessMap.channel), iridescenceMapUv: nt2 && g(s2.iridescenceMap.channel), iridescenceThicknessMapUv: it2 && g(s2.iridescenceThicknessMap.channel), sheenColorMapUv: rt2 && g(s2.sheenColorMap.channel), sheenRoughnessMapUv: st && g(s2.sheenRoughnessMap.channel), specularMapUv: at && g(s2.specularMap.channel), specularColorMapUv: ot2 && g(s2.specularColorMap.channel), specularIntensityMapUv: lt2 && g(s2.specularIntensityMap.channel), transmissionMapUv: ct2 && g(s2.transmissionMap.channel), thicknessMapUv: ht2 && g(s2.thicknessMap.channel), alphaMapUv: pt2 && g(s2.alphaMap.channel), vertexTangents: !!y.attributes.tangent && (V || j), vertexColors: s2.vertexColors, vertexAlphas: true === s2.vertexColors && !!y.attributes.color && 4 === y.attributes.color.itemSize, vertexUv1s: _t2, vertexUv2s: vt, vertexUv3s: xt2, pointsUvs: true === v.isPoints && !!y.attributes.uv && (D || pt2), fog: !!x, useFog: true === s2.fog, fogExp2: x && x.isFogExp2, flatShading: true === s2.flatShading, sizeAttenuation: true === s2.sizeAttenuation, logarithmicDepthBuffer: u2, skinning: true === v.isSkinnedMesh, morphTargets: void 0 !== y.morphAttributes.position, morphNormals: void 0 !== y.morphAttributes.normal, morphColors: void 0 !== y.morphAttributes.color, morphTargetsCount: w, morphTextureStride: L2, numDirLights: o2.directional.length, numPointLights: o2.point.length, numSpotLights: o2.spot.length, numSpotLightMaps: o2.spotLightMap.length, numRectAreaLights: o2.rectArea.length, numHemiLights: o2.hemi.length, numDirLightShadows: o2.directionalShadowMap.length, numPointLightShadows: o2.pointShadowMap.length, numSpotLightShadows: o2.spotShadowMap.length, numSpotLightShadowsWithMaps: o2.numSpotLightShadowsWithMaps, numLightProbes: o2.numLightProbes, numClippingPlanes: a.numPlanes, numClipIntersection: a.numIntersection, dithering: s2.dithering, shadowMapEnabled: t2.shadowMap.enabled && c3.length > 0, shadowMapType: t2.shadowMap.type, toneMapping: yt, useLegacyLights: t2._useLegacyLights, decodeVideoTexture: D && true === s2.map.isVideoTexture && mi.getTransfer(s2.map.colorSpace) === $e, premultipliedAlpha: s2.premultipliedAlpha, doubleSided: 2 === s2.side, flipSided: s2.side === d, useDepthPacking: s2.depthPacking >= 0, depthPacking: s2.depthPacking || 0, index0AttributeName: s2.index0AttributeName, extensionDerivatives: gt2 && true === s2.extensions.derivatives, extensionFragDepth: gt2 && true === s2.extensions.fragDepth, extensionDrawBuffers: gt2 && true === s2.extensions.drawBuffers, extensionShaderTextureLOD: gt2 && true === s2.extensions.shaderTextureLOD, extensionClipCullDistance: gt2 && s2.extensions.clipCullDistance && i.has("WEBGL_clip_cull_distance"), rendererExtensionFragDepth: h2 || i.has("EXT_frag_depth"), rendererExtensionDrawBuffers: h2 || i.has("WEBGL_draw_buffers"), rendererExtensionShaderTextureLod: h2 || i.has("EXT_shader_texture_lod"), rendererExtensionParallelShaderCompile: i.has("KHR_parallel_shader_compile"), customProgramCacheKey: s2.customProgramCacheKey() };
    }, getProgramCacheKey: function(e2) {
      const n2 = [];
      if (e2.shaderID ? n2.push(e2.shaderID) : (n2.push(e2.customVertexShaderID), n2.push(e2.customFragmentShaderID)), void 0 !== e2.defines) for (const t3 in e2.defines) n2.push(t3), n2.push(e2.defines[t3]);
      return false === e2.isRawShaderMaterial && (!function(t3, e3) {
        t3.push(e3.precision), t3.push(e3.outputColorSpace), t3.push(e3.envMapMode), t3.push(e3.envMapCubeUVHeight), t3.push(e3.mapUv), t3.push(e3.alphaMapUv), t3.push(e3.lightMapUv), t3.push(e3.aoMapUv), t3.push(e3.bumpMapUv), t3.push(e3.normalMapUv), t3.push(e3.displacementMapUv), t3.push(e3.emissiveMapUv), t3.push(e3.metalnessMapUv), t3.push(e3.roughnessMapUv), t3.push(e3.anisotropyMapUv), t3.push(e3.clearcoatMapUv), t3.push(e3.clearcoatNormalMapUv), t3.push(e3.clearcoatRoughnessMapUv), t3.push(e3.iridescenceMapUv), t3.push(e3.iridescenceThicknessMapUv), t3.push(e3.sheenColorMapUv), t3.push(e3.sheenRoughnessMapUv), t3.push(e3.specularMapUv), t3.push(e3.specularColorMapUv), t3.push(e3.specularIntensityMapUv), t3.push(e3.transmissionMapUv), t3.push(e3.thicknessMapUv), t3.push(e3.combine), t3.push(e3.fogExp2), t3.push(e3.sizeAttenuation), t3.push(e3.morphTargetsCount), t3.push(e3.morphAttributeCount), t3.push(e3.numDirLights), t3.push(e3.numPointLights), t3.push(e3.numSpotLights), t3.push(e3.numSpotLightMaps), t3.push(e3.numHemiLights), t3.push(e3.numRectAreaLights), t3.push(e3.numDirLightShadows), t3.push(e3.numPointLightShadows), t3.push(e3.numSpotLightShadows), t3.push(e3.numSpotLightShadowsWithMaps), t3.push(e3.numLightProbes), t3.push(e3.shadowMapType), t3.push(e3.toneMapping), t3.push(e3.numClippingPlanes), t3.push(e3.numClipIntersection), t3.push(e3.depthPacking);
      }(n2, e2), function(t3, e3) {
        o.disableAll(), e3.isWebGL2 && o.enable(0);
        e3.supportsVertexTextures && o.enable(1);
        e3.instancing && o.enable(2);
        e3.instancingColor && o.enable(3);
        e3.matcap && o.enable(4);
        e3.envMap && o.enable(5);
        e3.normalMapObjectSpace && o.enable(6);
        e3.normalMapTangentSpace && o.enable(7);
        e3.clearcoat && o.enable(8);
        e3.iridescence && o.enable(9);
        e3.alphaTest && o.enable(10);
        e3.vertexColors && o.enable(11);
        e3.vertexAlphas && o.enable(12);
        e3.vertexUv1s && o.enable(13);
        e3.vertexUv2s && o.enable(14);
        e3.vertexUv3s && o.enable(15);
        e3.vertexTangents && o.enable(16);
        e3.anisotropy && o.enable(17);
        e3.alphaHash && o.enable(18);
        e3.batching && o.enable(19);
        t3.push(o.mask), o.disableAll(), e3.fog && o.enable(0);
        e3.useFog && o.enable(1);
        e3.flatShading && o.enable(2);
        e3.logarithmicDepthBuffer && o.enable(3);
        e3.skinning && o.enable(4);
        e3.morphTargets && o.enable(5);
        e3.morphNormals && o.enable(6);
        e3.morphColors && o.enable(7);
        e3.premultipliedAlpha && o.enable(8);
        e3.shadowMapEnabled && o.enable(9);
        e3.useLegacyLights && o.enable(10);
        e3.doubleSided && o.enable(11);
        e3.flipSided && o.enable(12);
        e3.useDepthPacking && o.enable(13);
        e3.dithering && o.enable(14);
        e3.transmission && o.enable(15);
        e3.sheen && o.enable(16);
        e3.opaque && o.enable(17);
        e3.pointsUvs && o.enable(18);
        e3.decodeVideoTexture && o.enable(19);
        t3.push(o.mask);
      }(n2, e2), n2.push(t2.outputColorSpace)), n2.push(e2.customProgramCacheKey), n2.join();
    }, getUniforms: function(t3) {
      const e2 = f[t3.type];
      let n2;
      if (e2) {
        const t4 = _a[e2];
        n2 = Ks.clone(t4.uniforms);
      } else n2 = t3.uniforms;
      return n2;
    }, acquireProgram: function(e2, n2) {
      let i2;
      for (let t3 = 0, e3 = c2.length; t3 < e3; t3++) {
        const e4 = c2[t3];
        if (e4.cacheKey === n2) {
          i2 = e4, ++i2.usedTimes;
          break;
        }
      }
      return void 0 === i2 && (i2 = new Ml(t2, n2, e2, s), c2.push(i2)), i2;
    }, releaseProgram: function(t3) {
      if (0 == --t3.usedTimes) {
        const e2 = c2.indexOf(t3);
        c2[e2] = c2[c2.length - 1], c2.pop(), t3.destroy();
      }
    }, releaseShaderCache: function(t3) {
      l2.remove(t3);
    }, programs: c2, dispose: function() {
      l2.dispose();
    } };
  }
  function wl() {
    let t2 = /* @__PURE__ */ new WeakMap();
    return { get: function(e) {
      let n = t2.get(e);
      return void 0 === n && (n = {}, t2.set(e, n)), n;
    }, remove: function(e) {
      t2.delete(e);
    }, update: function(e, n, i) {
      t2.get(e)[n] = i;
    }, dispose: function() {
      t2 = /* @__PURE__ */ new WeakMap();
    } };
  }
  function Al(t2, e) {
    return t2.groupOrder !== e.groupOrder ? t2.groupOrder - e.groupOrder : t2.renderOrder !== e.renderOrder ? t2.renderOrder - e.renderOrder : t2.material.id !== e.material.id ? t2.material.id - e.material.id : t2.z !== e.z ? t2.z - e.z : t2.id - e.id;
  }
  function Rl(t2, e) {
    return t2.groupOrder !== e.groupOrder ? t2.groupOrder - e.groupOrder : t2.renderOrder !== e.renderOrder ? t2.renderOrder - e.renderOrder : t2.z !== e.z ? e.z - t2.z : t2.id - e.id;
  }
  function Cl() {
    const t2 = [];
    let e = 0;
    const n = [], i = [], r = [];
    function s(n2, i2, r2, s2, a, o) {
      let l2 = t2[e];
      return void 0 === l2 ? (l2 = { id: n2.id, object: n2, geometry: i2, material: r2, groupOrder: s2, renderOrder: n2.renderOrder, z: a, group: o }, t2[e] = l2) : (l2.id = n2.id, l2.object = n2, l2.geometry = i2, l2.material = r2, l2.groupOrder = s2, l2.renderOrder = n2.renderOrder, l2.z = a, l2.group = o), e++, l2;
    }
    return { opaque: n, transmissive: i, transparent: r, init: function() {
      e = 0, n.length = 0, i.length = 0, r.length = 0;
    }, push: function(t3, e2, a, o, l2, c2) {
      const h2 = s(t3, e2, a, o, l2, c2);
      a.transmission > 0 ? i.push(h2) : true === a.transparent ? r.push(h2) : n.push(h2);
    }, unshift: function(t3, e2, a, o, l2, c2) {
      const h2 = s(t3, e2, a, o, l2, c2);
      a.transmission > 0 ? i.unshift(h2) : true === a.transparent ? r.unshift(h2) : n.unshift(h2);
    }, finish: function() {
      for (let n2 = e, i2 = t2.length; n2 < i2; n2++) {
        const e2 = t2[n2];
        if (null === e2.id) break;
        e2.id = null, e2.object = null, e2.geometry = null, e2.material = null, e2.group = null;
      }
    }, sort: function(t3, e2) {
      n.length > 1 && n.sort(t3 || Al), i.length > 1 && i.sort(e2 || Rl), r.length > 1 && r.sort(e2 || Rl);
    } };
  }
  function Pl() {
    let t2 = /* @__PURE__ */ new WeakMap();
    return { get: function(e, n) {
      const i = t2.get(e);
      let r;
      return void 0 === i ? (r = new Cl(), t2.set(e, [r])) : n >= i.length ? (r = new Cl(), i.push(r)) : r = i[n], r;
    }, dispose: function() {
      t2 = /* @__PURE__ */ new WeakMap();
    } };
  }
  function Ll() {
    const t2 = {};
    return { get: function(e) {
      if (void 0 !== t2[e.id]) return t2[e.id];
      let n;
      switch (e.type) {
        case "DirectionalLight":
          n = { direction: new Ui(), color: new Kr() };
          break;
        case "SpotLight":
          n = { position: new Ui(), direction: new Ui(), color: new Kr(), distance: 0, coneCos: 0, penumbraCos: 0, decay: 0 };
          break;
        case "PointLight":
          n = { position: new Ui(), color: new Kr(), distance: 0, decay: 0 };
          break;
        case "HemisphereLight":
          n = { direction: new Ui(), skyColor: new Kr(), groundColor: new Kr() };
          break;
        case "RectAreaLight":
          n = { color: new Kr(), position: new Ui(), halfWidth: new Ui(), halfHeight: new Ui() };
      }
      return t2[e.id] = n, n;
    } };
  }
  var Il = 0;
  function Ul(t2, e) {
    return (e.castShadow ? 2 : 0) - (t2.castShadow ? 2 : 0) + (e.map ? 1 : 0) - (t2.map ? 1 : 0);
  }
  function Nl(t2, e) {
    const n = new Ll(), i = /* @__PURE__ */ function() {
      const t3 = {};
      return { get: function(e2) {
        if (void 0 !== t3[e2.id]) return t3[e2.id];
        let n2;
        switch (e2.type) {
          case "DirectionalLight":
          case "SpotLight":
            n2 = { shadowBias: 0, shadowNormalBias: 0, shadowRadius: 1, shadowMapSize: new ti() };
            break;
          case "PointLight":
            n2 = { shadowBias: 0, shadowNormalBias: 0, shadowRadius: 1, shadowMapSize: new ti(), shadowCameraNear: 1, shadowCameraFar: 1e3 };
        }
        return t3[e2.id] = n2, n2;
      } };
    }(), r = { version: 0, hash: { directionalLength: -1, pointLength: -1, spotLength: -1, rectAreaLength: -1, hemiLength: -1, numDirectionalShadows: -1, numPointShadows: -1, numSpotShadows: -1, numSpotMaps: -1, numLightProbes: -1 }, ambient: [0, 0, 0], probe: [], directional: [], directionalShadow: [], directionalShadowMap: [], directionalShadowMatrix: [], spot: [], spotLightMap: [], spotShadow: [], spotShadowMap: [], spotLightMatrix: [], rectArea: [], rectAreaLTC1: null, rectAreaLTC2: null, point: [], pointShadow: [], pointShadowMap: [], pointShadowMatrix: [], hemi: [], numSpotLightShadowsWithMaps: 0, numLightProbes: 0 };
    for (let t3 = 0; t3 < 9; t3++) r.probe.push(new Ui());
    const s = new Ui(), a = new cr(), o = new cr();
    return { setup: function(s2, a2) {
      let o2 = 0, l2 = 0, c2 = 0;
      for (let t3 = 0; t3 < 9; t3++) r.probe[t3].set(0, 0, 0);
      let h2 = 0, u2 = 0, d2 = 0, p2 = 0, m = 0, f = 0, g = 0, _ = 0, v = 0, x = 0, y = 0;
      s2.sort(Ul);
      const M2 = true === a2 ? Math.PI : 1;
      for (let t3 = 0, e2 = s2.length; t3 < e2; t3++) {
        const e3 = s2[t3], a3 = e3.color, S2 = e3.intensity, b = e3.distance, E = e3.shadow && e3.shadow.map ? e3.shadow.map.texture : null;
        if (e3.isAmbientLight) o2 += a3.r * S2 * M2, l2 += a3.g * S2 * M2, c2 += a3.b * S2 * M2;
        else if (e3.isLightProbe) {
          for (let t4 = 0; t4 < 9; t4++) r.probe[t4].addScaledVector(e3.sh.coefficients[t4], S2);
          y++;
        } else if (e3.isDirectionalLight) {
          const t4 = n.get(e3);
          if (t4.color.copy(e3.color).multiplyScalar(e3.intensity * M2), e3.castShadow) {
            const t5 = e3.shadow, n2 = i.get(e3);
            n2.shadowBias = t5.bias, n2.shadowNormalBias = t5.normalBias, n2.shadowRadius = t5.radius, n2.shadowMapSize = t5.mapSize, r.directionalShadow[h2] = n2, r.directionalShadowMap[h2] = E, r.directionalShadowMatrix[h2] = e3.shadow.matrix, f++;
          }
          r.directional[h2] = t4, h2++;
        } else if (e3.isSpotLight) {
          const t4 = n.get(e3);
          t4.position.setFromMatrixPosition(e3.matrixWorld), t4.color.copy(a3).multiplyScalar(S2 * M2), t4.distance = b, t4.coneCos = Math.cos(e3.angle), t4.penumbraCos = Math.cos(e3.angle * (1 - e3.penumbra)), t4.decay = e3.decay, r.spot[d2] = t4;
          const s3 = e3.shadow;
          if (e3.map && (r.spotLightMap[v] = e3.map, v++, s3.updateMatrices(e3), e3.castShadow && x++), r.spotLightMatrix[d2] = s3.matrix, e3.castShadow) {
            const t5 = i.get(e3);
            t5.shadowBias = s3.bias, t5.shadowNormalBias = s3.normalBias, t5.shadowRadius = s3.radius, t5.shadowMapSize = s3.mapSize, r.spotShadow[d2] = t5, r.spotShadowMap[d2] = E, _++;
          }
          d2++;
        } else if (e3.isRectAreaLight) {
          const t4 = n.get(e3);
          t4.color.copy(a3).multiplyScalar(S2), t4.halfWidth.set(0.5 * e3.width, 0, 0), t4.halfHeight.set(0, 0.5 * e3.height, 0), r.rectArea[p2] = t4, p2++;
        } else if (e3.isPointLight) {
          const t4 = n.get(e3);
          if (t4.color.copy(e3.color).multiplyScalar(e3.intensity * M2), t4.distance = e3.distance, t4.decay = e3.decay, e3.castShadow) {
            const t5 = e3.shadow, n2 = i.get(e3);
            n2.shadowBias = t5.bias, n2.shadowNormalBias = t5.normalBias, n2.shadowRadius = t5.radius, n2.shadowMapSize = t5.mapSize, n2.shadowCameraNear = t5.camera.near, n2.shadowCameraFar = t5.camera.far, r.pointShadow[u2] = n2, r.pointShadowMap[u2] = E, r.pointShadowMatrix[u2] = e3.shadow.matrix, g++;
          }
          r.point[u2] = t4, u2++;
        } else if (e3.isHemisphereLight) {
          const t4 = n.get(e3);
          t4.skyColor.copy(e3.color).multiplyScalar(S2 * M2), t4.groundColor.copy(e3.groundColor).multiplyScalar(S2 * M2), r.hemi[m] = t4, m++;
        }
      }
      p2 > 0 && (e.isWebGL2 ? true === t2.has("OES_texture_float_linear") ? (r.rectAreaLTC1 = ga.LTC_FLOAT_1, r.rectAreaLTC2 = ga.LTC_FLOAT_2) : (r.rectAreaLTC1 = ga.LTC_HALF_1, r.rectAreaLTC2 = ga.LTC_HALF_2) : true === t2.has("OES_texture_float_linear") ? (r.rectAreaLTC1 = ga.LTC_FLOAT_1, r.rectAreaLTC2 = ga.LTC_FLOAT_2) : true === t2.has("OES_texture_half_float_linear") ? (r.rectAreaLTC1 = ga.LTC_HALF_1, r.rectAreaLTC2 = ga.LTC_HALF_2) : console.error("THREE.WebGLRenderer: Unable to use RectAreaLight. Missing WebGL extensions.")), r.ambient[0] = o2, r.ambient[1] = l2, r.ambient[2] = c2;
      const S = r.hash;
      S.directionalLength === h2 && S.pointLength === u2 && S.spotLength === d2 && S.rectAreaLength === p2 && S.hemiLength === m && S.numDirectionalShadows === f && S.numPointShadows === g && S.numSpotShadows === _ && S.numSpotMaps === v && S.numLightProbes === y || (r.directional.length = h2, r.spot.length = d2, r.rectArea.length = p2, r.point.length = u2, r.hemi.length = m, r.directionalShadow.length = f, r.directionalShadowMap.length = f, r.pointShadow.length = g, r.pointShadowMap.length = g, r.spotShadow.length = _, r.spotShadowMap.length = _, r.directionalShadowMatrix.length = f, r.pointShadowMatrix.length = g, r.spotLightMatrix.length = _ + v - x, r.spotLightMap.length = v, r.numSpotLightShadowsWithMaps = x, r.numLightProbes = y, S.directionalLength = h2, S.pointLength = u2, S.spotLength = d2, S.rectAreaLength = p2, S.hemiLength = m, S.numDirectionalShadows = f, S.numPointShadows = g, S.numSpotShadows = _, S.numSpotMaps = v, S.numLightProbes = y, r.version = Il++);
    }, setupView: function(t3, e2) {
      let n2 = 0, i2 = 0, l2 = 0, c2 = 0, h2 = 0;
      const u2 = e2.matrixWorldInverse;
      for (let e3 = 0, d2 = t3.length; e3 < d2; e3++) {
        const d3 = t3[e3];
        if (d3.isDirectionalLight) {
          const t4 = r.directional[n2];
          t4.direction.setFromMatrixPosition(d3.matrixWorld), s.setFromMatrixPosition(d3.target.matrixWorld), t4.direction.sub(s), t4.direction.transformDirection(u2), n2++;
        } else if (d3.isSpotLight) {
          const t4 = r.spot[l2];
          t4.position.setFromMatrixPosition(d3.matrixWorld), t4.position.applyMatrix4(u2), t4.direction.setFromMatrixPosition(d3.matrixWorld), s.setFromMatrixPosition(d3.target.matrixWorld), t4.direction.sub(s), t4.direction.transformDirection(u2), l2++;
        } else if (d3.isRectAreaLight) {
          const t4 = r.rectArea[c2];
          t4.position.setFromMatrixPosition(d3.matrixWorld), t4.position.applyMatrix4(u2), o.identity(), a.copy(d3.matrixWorld), a.premultiply(u2), o.extractRotation(a), t4.halfWidth.set(0.5 * d3.width, 0, 0), t4.halfHeight.set(0, 0.5 * d3.height, 0), t4.halfWidth.applyMatrix4(o), t4.halfHeight.applyMatrix4(o), c2++;
        } else if (d3.isPointLight) {
          const t4 = r.point[i2];
          t4.position.setFromMatrixPosition(d3.matrixWorld), t4.position.applyMatrix4(u2), i2++;
        } else if (d3.isHemisphereLight) {
          const t4 = r.hemi[h2];
          t4.direction.setFromMatrixPosition(d3.matrixWorld), t4.direction.transformDirection(u2), h2++;
        }
      }
    }, state: r };
  }
  function Dl(t2, e) {
    const n = new Nl(t2, e), i = [], r = [];
    return { init: function() {
      i.length = 0, r.length = 0;
    }, state: { lightsArray: i, shadowsArray: r, lights: n }, setupLights: function(t3) {
      n.setup(i, t3);
    }, setupLightsView: function(t3) {
      n.setupView(i, t3);
    }, pushLight: function(t3) {
      i.push(t3);
    }, pushShadow: function(t3) {
      r.push(t3);
    } };
  }
  function Ol(t2, e) {
    let n = /* @__PURE__ */ new WeakMap();
    return { get: function(i, r = 0) {
      const s = n.get(i);
      let a;
      return void 0 === s ? (a = new Dl(t2, e), n.set(i, [a])) : r >= s.length ? (a = new Dl(t2, e), s.push(a)) : a = s[r], a;
    }, dispose: function() {
      n = /* @__PURE__ */ new WeakMap();
    } };
  }
  var Fl = class extends ts {
    constructor(t2) {
      super(), this.isMeshDepthMaterial = true, this.type = "MeshDepthMaterial", this.depthPacking = 3200, this.map = null, this.alphaMap = null, this.displacementMap = null, this.displacementScale = 1, this.displacementBias = 0, this.wireframe = false, this.wireframeLinewidth = 1, this.setValues(t2);
    }
    copy(t2) {
      return super.copy(t2), this.depthPacking = t2.depthPacking, this.map = t2.map, this.alphaMap = t2.alphaMap, this.displacementMap = t2.displacementMap, this.displacementScale = t2.displacementScale, this.displacementBias = t2.displacementBias, this.wireframe = t2.wireframe, this.wireframeLinewidth = t2.wireframeLinewidth, this;
    }
  };
  var Bl = class extends ts {
    constructor(t2) {
      super(), this.isMeshDistanceMaterial = true, this.type = "MeshDistanceMaterial", this.map = null, this.alphaMap = null, this.displacementMap = null, this.displacementScale = 1, this.displacementBias = 0, this.setValues(t2);
    }
    copy(t2) {
      return super.copy(t2), this.map = t2.map, this.alphaMap = t2.alphaMap, this.displacementMap = t2.displacementMap, this.displacementScale = t2.displacementScale, this.displacementBias = t2.displacementBias, this;
    }
  };
  function zl(t2, e, n) {
    let i = new ua();
    const r = new ti(), s = new ti(), a = new Ei(), o = new Fl({ depthPacking: 3201 }), c2 = new Bl(), p2 = {}, m = n.maxTextureSize, f = { [u]: d, [d]: u, 2: 2 }, g = new $s({ defines: { VSM_SAMPLES: 8 }, uniforms: { shadow_pass: { value: null }, resolution: { value: new ti() }, radius: { value: 4 } }, vertexShader: "void main() {\n	gl_Position = vec4( position, 1.0 );\n}", fragmentShader: "uniform sampler2D shadow_pass;\nuniform vec2 resolution;\nuniform float radius;\n#include <packing>\nvoid main() {\n	const float samples = float( VSM_SAMPLES );\n	float mean = 0.0;\n	float squared_mean = 0.0;\n	float uvStride = samples <= 1.0 ? 0.0 : 2.0 / ( samples - 1.0 );\n	float uvStart = samples <= 1.0 ? 0.0 : - 1.0;\n	for ( float i = 0.0; i < samples; i ++ ) {\n		float uvOffset = uvStart + i * uvStride;\n		#ifdef HORIZONTAL_PASS\n			vec2 distribution = unpackRGBATo2Half( texture2D( shadow_pass, ( gl_FragCoord.xy + vec2( uvOffset, 0.0 ) * radius ) / resolution ) );\n			mean += distribution.x;\n			squared_mean += distribution.y * distribution.y + distribution.x * distribution.x;\n		#else\n			float depth = unpackRGBAToDepth( texture2D( shadow_pass, ( gl_FragCoord.xy + vec2( 0.0, uvOffset ) * radius ) / resolution ) );\n			mean += depth;\n			squared_mean += depth * depth;\n		#endif\n	}\n	mean = mean / samples;\n	squared_mean = squared_mean / samples;\n	float std_dev = sqrt( squared_mean - mean * mean );\n	gl_FragColor = pack2HalfToRGBA( vec2( mean, std_dev ) );\n}" }), _ = g.clone();
    _.defines.HORIZONTAL_PASS = 1;
    const v = new As();
    v.setAttribute("position", new cs(new Float32Array([-1, -1, 0.5, 3, -1, 0.5, -1, 3, 0.5]), 3));
    const x = new Xs(v, g), y = this;
    this.enabled = false, this.autoUpdate = true, this.needsUpdate = false, this.type = l;
    let M2 = this.type;
    function S(n2, i2) {
      const s2 = e.update(x);
      g.defines.VSM_SAMPLES !== n2.blurSamples && (g.defines.VSM_SAMPLES = n2.blurSamples, _.defines.VSM_SAMPLES = n2.blurSamples, g.needsUpdate = true, _.needsUpdate = true), null === n2.mapPass && (n2.mapPass = new wi(r.x, r.y)), g.uniforms.shadow_pass.value = n2.map.texture, g.uniforms.resolution.value = n2.mapSize, g.uniforms.radius.value = n2.radius, t2.setRenderTarget(n2.mapPass), t2.clear(), t2.renderBufferDirect(i2, null, s2, g, x, null), _.uniforms.shadow_pass.value = n2.mapPass.texture, _.uniforms.resolution.value = n2.mapSize, _.uniforms.radius.value = n2.radius, t2.setRenderTarget(n2.map), t2.clear(), t2.renderBufferDirect(i2, null, s2, _, x, null);
    }
    function b(e2, n2, i2, r2) {
      let s2 = null;
      const a2 = true === i2.isPointLight ? e2.customDistanceMaterial : e2.customDepthMaterial;
      if (void 0 !== a2) s2 = a2;
      else if (s2 = true === i2.isPointLight ? c2 : o, t2.localClippingEnabled && true === n2.clipShadows && Array.isArray(n2.clippingPlanes) && 0 !== n2.clippingPlanes.length || n2.displacementMap && 0 !== n2.displacementScale || n2.alphaMap && n2.alphaTest > 0 || n2.map && n2.alphaTest > 0) {
        const t3 = s2.uuid, e3 = n2.uuid;
        let i3 = p2[t3];
        void 0 === i3 && (i3 = {}, p2[t3] = i3);
        let r3 = i3[e3];
        void 0 === r3 && (r3 = s2.clone(), i3[e3] = r3, n2.addEventListener("dispose", T)), s2 = r3;
      }
      if (s2.visible = n2.visible, s2.wireframe = n2.wireframe, s2.side = r2 === h ? null !== n2.shadowSide ? n2.shadowSide : n2.side : null !== n2.shadowSide ? n2.shadowSide : f[n2.side], s2.alphaMap = n2.alphaMap, s2.alphaTest = n2.alphaTest, s2.map = n2.map, s2.clipShadows = n2.clipShadows, s2.clippingPlanes = n2.clippingPlanes, s2.clipIntersection = n2.clipIntersection, s2.displacementMap = n2.displacementMap, s2.displacementScale = n2.displacementScale, s2.displacementBias = n2.displacementBias, s2.wireframeLinewidth = n2.wireframeLinewidth, s2.linewidth = n2.linewidth, true === i2.isPointLight && true === s2.isMeshDistanceMaterial) {
        t2.properties.get(s2).light = i2;
      }
      return s2;
    }
    function E(n2, r2, s2, a2, o2) {
      if (false === n2.visible) return;
      if (n2.layers.test(r2.layers) && (n2.isMesh || n2.isLine || n2.isPoints) && (n2.castShadow || n2.receiveShadow && o2 === h) && (!n2.frustumCulled || i.intersectsObject(n2))) {
        n2.modelViewMatrix.multiplyMatrices(s2.matrixWorldInverse, n2.matrixWorld);
        const i2 = e.update(n2), l3 = n2.material;
        if (Array.isArray(l3)) {
          const e2 = i2.groups;
          for (let c3 = 0, h2 = e2.length; c3 < h2; c3++) {
            const h3 = e2[c3], u2 = l3[h3.materialIndex];
            if (u2 && u2.visible) {
              const e3 = b(n2, u2, a2, o2);
              n2.onBeforeShadow(t2, n2, r2, s2, i2, e3, h3), t2.renderBufferDirect(s2, null, i2, e3, n2, h3), n2.onAfterShadow(t2, n2, r2, s2, i2, e3, h3);
            }
          }
        } else if (l3.visible) {
          const e2 = b(n2, l3, a2, o2);
          n2.onBeforeShadow(t2, n2, r2, s2, i2, e2, null), t2.renderBufferDirect(s2, null, i2, e2, n2, null), n2.onAfterShadow(t2, n2, r2, s2, i2, e2, null);
        }
      }
      const l2 = n2.children;
      for (let t3 = 0, e2 = l2.length; t3 < e2; t3++) E(l2[t3], r2, s2, a2, o2);
    }
    function T(t3) {
      t3.target.removeEventListener("dispose", T);
      for (const e2 in p2) {
        const n2 = p2[e2], i2 = t3.target.uuid;
        if (i2 in n2) {
          n2[i2].dispose(), delete n2[i2];
        }
      }
    }
    this.render = function(e2, n2, o2) {
      if (false === y.enabled) return;
      if (false === y.autoUpdate && false === y.needsUpdate) return;
      if (0 === e2.length) return;
      const l2 = t2.getRenderTarget(), c3 = t2.getActiveCubeFace(), u2 = t2.getActiveMipmapLevel(), d2 = t2.state;
      d2.setBlending(0), d2.buffers.color.setClear(1, 1, 1, 1), d2.buffers.depth.setTest(true), d2.setScissorTest(false);
      const p3 = M2 !== h && this.type === h, f2 = M2 === h && this.type !== h;
      for (let l3 = 0, c4 = e2.length; l3 < c4; l3++) {
        const c5 = e2[l3], u3 = c5.shadow;
        if (void 0 === u3) {
          console.warn("THREE.WebGLShadowMap:", c5, "has no shadow.");
          continue;
        }
        if (false === u3.autoUpdate && false === u3.needsUpdate) continue;
        r.copy(u3.mapSize);
        const g2 = u3.getFrameExtents();
        if (r.multiply(g2), s.copy(u3.mapSize), (r.x > m || r.y > m) && (r.x > m && (s.x = Math.floor(m / g2.x), r.x = s.x * g2.x, u3.mapSize.x = s.x), r.y > m && (s.y = Math.floor(m / g2.y), r.y = s.y * g2.y, u3.mapSize.y = s.y)), null === u3.map || true === p3 || true === f2) {
          const t3 = this.type !== h ? { minFilter: gt, magFilter: gt } : {};
          null !== u3.map && u3.map.dispose(), u3.map = new wi(r.x, r.y, t3), u3.map.texture.name = c5.name + ".shadowMap", u3.camera.updateProjectionMatrix();
        }
        t2.setRenderTarget(u3.map), t2.clear();
        const _2 = u3.getViewportCount();
        for (let t3 = 0; t3 < _2; t3++) {
          const e3 = u3.getViewport(t3);
          a.set(s.x * e3.x, s.y * e3.y, s.x * e3.z, s.y * e3.w), d2.viewport(a), u3.updateMatrices(c5, t3), i = u3.getFrustum(), E(n2, o2, u3.camera, c5, this.type);
        }
        true !== u3.isPointLightShadow && this.type === h && S(u3, o2), u3.needsUpdate = false;
      }
      M2 = this.type, y.needsUpdate = false, t2.setRenderTarget(l2, c3, u2);
    };
  }
  function Hl(t2, e, n) {
    const i = n.isWebGL2;
    const r = new function() {
      let e2 = false;
      const n2 = new Ei();
      let i2 = null;
      const r2 = new Ei(0, 0, 0, 0);
      return { setMask: function(n3) {
        i2 === n3 || e2 || (t2.colorMask(n3, n3, n3, n3), i2 = n3);
      }, setLocked: function(t3) {
        e2 = t3;
      }, setClear: function(e3, i3, s2, a2, o2) {
        true === o2 && (e3 *= a2, i3 *= a2, s2 *= a2), n2.set(e3, i3, s2, a2), false === r2.equals(n2) && (t2.clearColor(e3, i3, s2, a2), r2.copy(n2));
      }, reset: function() {
        e2 = false, i2 = null, r2.set(-1, 0, 0, 0);
      } };
    }(), s = new function() {
      let e2 = false, n2 = null, i2 = null, r2 = null;
      return { setTest: function(e3) {
        e3 ? j(t2.DEPTH_TEST) : q(t2.DEPTH_TEST);
      }, setMask: function(i3) {
        n2 === i3 || e2 || (t2.depthMask(i3), n2 = i3);
      }, setFunc: function(e3) {
        if (i2 !== e3) {
          switch (e3) {
            case 0:
              t2.depthFunc(t2.NEVER);
              break;
            case 1:
              t2.depthFunc(t2.ALWAYS);
              break;
            case 2:
              t2.depthFunc(t2.LESS);
              break;
            case 3:
            default:
              t2.depthFunc(t2.LEQUAL);
              break;
            case 4:
              t2.depthFunc(t2.EQUAL);
              break;
            case 5:
              t2.depthFunc(t2.GEQUAL);
              break;
            case 6:
              t2.depthFunc(t2.GREATER);
              break;
            case 7:
              t2.depthFunc(t2.NOTEQUAL);
          }
          i2 = e3;
        }
      }, setLocked: function(t3) {
        e2 = t3;
      }, setClear: function(e3) {
        r2 !== e3 && (t2.clearDepth(e3), r2 = e3);
      }, reset: function() {
        e2 = false, n2 = null, i2 = null, r2 = null;
      } };
    }(), a = new function() {
      let e2 = false, n2 = null, i2 = null, r2 = null, s2 = null, a2 = null, o2 = null, l3 = null, c3 = null;
      return { setTest: function(n3) {
        e2 || (n3 ? j(t2.STENCIL_TEST) : q(t2.STENCIL_TEST));
      }, setMask: function(i3) {
        n2 === i3 || e2 || (t2.stencilMask(i3), n2 = i3);
      }, setFunc: function(e3, n3, a3) {
        i2 === e3 && r2 === n3 && s2 === a3 || (t2.stencilFunc(e3, n3, a3), i2 = e3, r2 = n3, s2 = a3);
      }, setOp: function(e3, n3, i3) {
        a2 === e3 && o2 === n3 && l3 === i3 || (t2.stencilOp(e3, n3, i3), a2 = e3, o2 = n3, l3 = i3);
      }, setLocked: function(t3) {
        e2 = t3;
      }, setClear: function(e3) {
        c3 !== e3 && (t2.clearStencil(e3), c3 = e3);
      }, reset: function() {
        e2 = false, n2 = null, i2 = null, r2 = null, s2 = null, a2 = null, o2 = null, l3 = null, c3 = null;
      } };
    }(), o = /* @__PURE__ */ new WeakMap(), l2 = /* @__PURE__ */ new WeakMap();
    let c2 = {}, h2 = {}, u2 = /* @__PURE__ */ new WeakMap(), p2 = [], m = null, f = false, g = null, _ = null, v = null, x = null, y = null, S = null, b = null, E = new Kr(0, 0, 0), T = 0, w = false, A = null, R = null, C = null, I = null, U = null;
    const N = t2.getParameter(t2.MAX_COMBINED_TEXTURE_IMAGE_UNITS);
    let D = false, O = 0;
    const F = t2.getParameter(t2.VERSION);
    -1 !== F.indexOf("WebGL") ? (O = parseFloat(/^WebGL (\d)/.exec(F)[1]), D = O >= 1) : -1 !== F.indexOf("OpenGL ES") && (O = parseFloat(/^OpenGL ES (\d)/.exec(F)[1]), D = O >= 2);
    let B = null, z = {};
    const H = t2.getParameter(t2.SCISSOR_BOX), V = t2.getParameter(t2.VIEWPORT), k = new Ei().fromArray(H), G = new Ei().fromArray(V);
    function W(e2, n2, r2, s2) {
      const a2 = new Uint8Array(4), o2 = t2.createTexture();
      t2.bindTexture(e2, o2), t2.texParameteri(e2, t2.TEXTURE_MIN_FILTER, t2.NEAREST), t2.texParameteri(e2, t2.TEXTURE_MAG_FILTER, t2.NEAREST);
      for (let o3 = 0; o3 < r2; o3++) !i || e2 !== t2.TEXTURE_3D && e2 !== t2.TEXTURE_2D_ARRAY ? t2.texImage2D(n2 + o3, 0, t2.RGBA, 1, 1, 0, t2.RGBA, t2.UNSIGNED_BYTE, a2) : t2.texImage3D(n2, 0, t2.RGBA, 1, 1, s2, 0, t2.RGBA, t2.UNSIGNED_BYTE, a2);
      return o2;
    }
    const X = {};
    function j(e2) {
      true !== c2[e2] && (t2.enable(e2), c2[e2] = true);
    }
    function q(e2) {
      false !== c2[e2] && (t2.disable(e2), c2[e2] = false);
    }
    X[t2.TEXTURE_2D] = W(t2.TEXTURE_2D, t2.TEXTURE_2D, 1), X[t2.TEXTURE_CUBE_MAP] = W(t2.TEXTURE_CUBE_MAP, t2.TEXTURE_CUBE_MAP_POSITIVE_X, 6), i && (X[t2.TEXTURE_2D_ARRAY] = W(t2.TEXTURE_2D_ARRAY, t2.TEXTURE_2D_ARRAY, 1, 1), X[t2.TEXTURE_3D] = W(t2.TEXTURE_3D, t2.TEXTURE_3D, 1, 1)), r.setClear(0, 0, 0, 1), s.setClear(1), a.setClear(0), j(t2.DEPTH_TEST), s.setFunc(3), K2(false), $2(1), j(t2.CULL_FACE), J2(0);
    const Y = { [M]: t2.FUNC_ADD, 101: t2.FUNC_SUBTRACT, 102: t2.FUNC_REVERSE_SUBTRACT };
    if (i) Y[103] = t2.MIN, Y[104] = t2.MAX;
    else {
      const t3 = e.get("EXT_blend_minmax");
      null !== t3 && (Y[103] = t3.MIN_EXT, Y[104] = t3.MAX_EXT);
    }
    const Z2 = { 200: t2.ZERO, 201: t2.ONE, 202: t2.SRC_COLOR, [P]: t2.SRC_ALPHA, 210: t2.SRC_ALPHA_SATURATE, 208: t2.DST_COLOR, 206: t2.DST_ALPHA, 203: t2.ONE_MINUS_SRC_COLOR, [L]: t2.ONE_MINUS_SRC_ALPHA, 209: t2.ONE_MINUS_DST_COLOR, 207: t2.ONE_MINUS_DST_ALPHA, 211: t2.CONSTANT_COLOR, 212: t2.ONE_MINUS_CONSTANT_COLOR, 213: t2.CONSTANT_ALPHA, 214: t2.ONE_MINUS_CONSTANT_ALPHA };
    function J2(e2, n2, i2, r2, s2, a2, o2, l3, c3, h3) {
      if (0 !== e2) {
        if (false === f && (j(t2.BLEND), f = true), 5 === e2) s2 = s2 || n2, a2 = a2 || i2, o2 = o2 || r2, n2 === _ && s2 === y || (t2.blendEquationSeparate(Y[n2], Y[s2]), _ = n2, y = s2), i2 === v && r2 === x && a2 === S && o2 === b || (t2.blendFuncSeparate(Z2[i2], Z2[r2], Z2[a2], Z2[o2]), v = i2, x = r2, S = a2, b = o2), false !== l3.equals(E) && c3 === T || (t2.blendColor(l3.r, l3.g, l3.b, c3), E.copy(l3), T = c3), g = e2, w = false;
        else if (e2 !== g || h3 !== w) {
          if (_ === M && y === M || (t2.blendEquation(t2.FUNC_ADD), _ = M, y = M), h3) switch (e2) {
            case 1:
              t2.blendFuncSeparate(t2.ONE, t2.ONE_MINUS_SRC_ALPHA, t2.ONE, t2.ONE_MINUS_SRC_ALPHA);
              break;
            case 2:
              t2.blendFunc(t2.ONE, t2.ONE);
              break;
            case 3:
              t2.blendFuncSeparate(t2.ZERO, t2.ONE_MINUS_SRC_COLOR, t2.ZERO, t2.ONE);
              break;
            case 4:
              t2.blendFuncSeparate(t2.ZERO, t2.SRC_COLOR, t2.ZERO, t2.SRC_ALPHA);
              break;
            default:
              console.error("THREE.WebGLState: Invalid blending: ", e2);
          }
          else switch (e2) {
            case 1:
              t2.blendFuncSeparate(t2.SRC_ALPHA, t2.ONE_MINUS_SRC_ALPHA, t2.ONE, t2.ONE_MINUS_SRC_ALPHA);
              break;
            case 2:
              t2.blendFunc(t2.SRC_ALPHA, t2.ONE);
              break;
            case 3:
              t2.blendFuncSeparate(t2.ZERO, t2.ONE_MINUS_SRC_COLOR, t2.ZERO, t2.ONE);
              break;
            case 4:
              t2.blendFunc(t2.ZERO, t2.SRC_COLOR);
              break;
            default:
              console.error("THREE.WebGLState: Invalid blending: ", e2);
          }
          v = null, x = null, S = null, b = null, E.set(0, 0, 0), T = 0, g = e2, w = h3;
        }
      } else true === f && (q(t2.BLEND), f = false);
    }
    function K2(e2) {
      A !== e2 && (e2 ? t2.frontFace(t2.CW) : t2.frontFace(t2.CCW), A = e2);
    }
    function $2(e2) {
      0 !== e2 ? (j(t2.CULL_FACE), e2 !== R && (1 === e2 ? t2.cullFace(t2.BACK) : 2 === e2 ? t2.cullFace(t2.FRONT) : t2.cullFace(t2.FRONT_AND_BACK))) : q(t2.CULL_FACE), R = e2;
    }
    function Q2(e2, n2, i2) {
      e2 ? (j(t2.POLYGON_OFFSET_FILL), I === n2 && U === i2 || (t2.polygonOffset(n2, i2), I = n2, U = i2)) : q(t2.POLYGON_OFFSET_FILL);
    }
    return { buffers: { color: r, depth: s, stencil: a }, enable: j, disable: q, bindFramebuffer: function(e2, n2) {
      return h2[e2] !== n2 && (t2.bindFramebuffer(e2, n2), h2[e2] = n2, i && (e2 === t2.DRAW_FRAMEBUFFER && (h2[t2.FRAMEBUFFER] = n2), e2 === t2.FRAMEBUFFER && (h2[t2.DRAW_FRAMEBUFFER] = n2)), true);
    }, drawBuffers: function(i2, r2) {
      let s2 = p2, a2 = false;
      if (i2) if (s2 = u2.get(r2), void 0 === s2 && (s2 = [], u2.set(r2, s2)), i2.isWebGLMultipleRenderTargets) {
        const e2 = i2.texture;
        if (s2.length !== e2.length || s2[0] !== t2.COLOR_ATTACHMENT0) {
          for (let n2 = 0, i3 = e2.length; n2 < i3; n2++) s2[n2] = t2.COLOR_ATTACHMENT0 + n2;
          s2.length = e2.length, a2 = true;
        }
      } else s2[0] !== t2.COLOR_ATTACHMENT0 && (s2[0] = t2.COLOR_ATTACHMENT0, a2 = true);
      else s2[0] !== t2.BACK && (s2[0] = t2.BACK, a2 = true);
      a2 && (n.isWebGL2 ? t2.drawBuffers(s2) : e.get("WEBGL_draw_buffers").drawBuffersWEBGL(s2));
    }, useProgram: function(e2) {
      return m !== e2 && (t2.useProgram(e2), m = e2, true);
    }, setBlending: J2, setMaterial: function(e2, n2) {
      2 === e2.side ? q(t2.CULL_FACE) : j(t2.CULL_FACE);
      let i2 = e2.side === d;
      n2 && (i2 = !i2), K2(i2), 1 === e2.blending && false === e2.transparent ? J2(0) : J2(e2.blending, e2.blendEquation, e2.blendSrc, e2.blendDst, e2.blendEquationAlpha, e2.blendSrcAlpha, e2.blendDstAlpha, e2.blendColor, e2.blendAlpha, e2.premultipliedAlpha), s.setFunc(e2.depthFunc), s.setTest(e2.depthTest), s.setMask(e2.depthWrite), r.setMask(e2.colorWrite);
      const o2 = e2.stencilWrite;
      a.setTest(o2), o2 && (a.setMask(e2.stencilWriteMask), a.setFunc(e2.stencilFunc, e2.stencilRef, e2.stencilFuncMask), a.setOp(e2.stencilFail, e2.stencilZFail, e2.stencilZPass)), Q2(e2.polygonOffset, e2.polygonOffsetFactor, e2.polygonOffsetUnits), true === e2.alphaToCoverage ? j(t2.SAMPLE_ALPHA_TO_COVERAGE) : q(t2.SAMPLE_ALPHA_TO_COVERAGE);
    }, setFlipSided: K2, setCullFace: $2, setLineWidth: function(e2) {
      e2 !== C && (D && t2.lineWidth(e2), C = e2);
    }, setPolygonOffset: Q2, setScissorTest: function(e2) {
      e2 ? j(t2.SCISSOR_TEST) : q(t2.SCISSOR_TEST);
    }, activeTexture: function(e2) {
      void 0 === e2 && (e2 = t2.TEXTURE0 + N - 1), B !== e2 && (t2.activeTexture(e2), B = e2);
    }, bindTexture: function(e2, n2, i2) {
      void 0 === i2 && (i2 = null === B ? t2.TEXTURE0 + N - 1 : B);
      let r2 = z[i2];
      void 0 === r2 && (r2 = { type: void 0, texture: void 0 }, z[i2] = r2), r2.type === e2 && r2.texture === n2 || (B !== i2 && (t2.activeTexture(i2), B = i2), t2.bindTexture(e2, n2 || X[e2]), r2.type = e2, r2.texture = n2);
    }, unbindTexture: function() {
      const e2 = z[B];
      void 0 !== e2 && void 0 !== e2.type && (t2.bindTexture(e2.type, null), e2.type = void 0, e2.texture = void 0);
    }, compressedTexImage2D: function() {
      try {
        t2.compressedTexImage2D.apply(t2, arguments);
      } catch (t3) {
        console.error("THREE.WebGLState:", t3);
      }
    }, compressedTexImage3D: function() {
      try {
        t2.compressedTexImage3D.apply(t2, arguments);
      } catch (t3) {
        console.error("THREE.WebGLState:", t3);
      }
    }, texImage2D: function() {
      try {
        t2.texImage2D.apply(t2, arguments);
      } catch (t3) {
        console.error("THREE.WebGLState:", t3);
      }
    }, texImage3D: function() {
      try {
        t2.texImage3D.apply(t2, arguments);
      } catch (t3) {
        console.error("THREE.WebGLState:", t3);
      }
    }, updateUBOMapping: function(e2, n2) {
      let i2 = l2.get(n2);
      void 0 === i2 && (i2 = /* @__PURE__ */ new WeakMap(), l2.set(n2, i2));
      let r2 = i2.get(e2);
      void 0 === r2 && (r2 = t2.getUniformBlockIndex(n2, e2.name), i2.set(e2, r2));
    }, uniformBlockBinding: function(e2, n2) {
      const i2 = l2.get(n2).get(e2);
      o.get(n2) !== i2 && (t2.uniformBlockBinding(n2, i2, e2.__bindingPointIndex), o.set(n2, i2));
    }, texStorage2D: function() {
      try {
        t2.texStorage2D.apply(t2, arguments);
      } catch (t3) {
        console.error("THREE.WebGLState:", t3);
      }
    }, texStorage3D: function() {
      try {
        t2.texStorage3D.apply(t2, arguments);
      } catch (t3) {
        console.error("THREE.WebGLState:", t3);
      }
    }, texSubImage2D: function() {
      try {
        t2.texSubImage2D.apply(t2, arguments);
      } catch (t3) {
        console.error("THREE.WebGLState:", t3);
      }
    }, texSubImage3D: function() {
      try {
        t2.texSubImage3D.apply(t2, arguments);
      } catch (t3) {
        console.error("THREE.WebGLState:", t3);
      }
    }, compressedTexSubImage2D: function() {
      try {
        t2.compressedTexSubImage2D.apply(t2, arguments);
      } catch (t3) {
        console.error("THREE.WebGLState:", t3);
      }
    }, compressedTexSubImage3D: function() {
      try {
        t2.compressedTexSubImage3D.apply(t2, arguments);
      } catch (t3) {
        console.error("THREE.WebGLState:", t3);
      }
    }, scissor: function(e2) {
      false === k.equals(e2) && (t2.scissor(e2.x, e2.y, e2.z, e2.w), k.copy(e2));
    }, viewport: function(e2) {
      false === G.equals(e2) && (t2.viewport(e2.x, e2.y, e2.z, e2.w), G.copy(e2));
    }, reset: function() {
      t2.disable(t2.BLEND), t2.disable(t2.CULL_FACE), t2.disable(t2.DEPTH_TEST), t2.disable(t2.POLYGON_OFFSET_FILL), t2.disable(t2.SCISSOR_TEST), t2.disable(t2.STENCIL_TEST), t2.disable(t2.SAMPLE_ALPHA_TO_COVERAGE), t2.blendEquation(t2.FUNC_ADD), t2.blendFunc(t2.ONE, t2.ZERO), t2.blendFuncSeparate(t2.ONE, t2.ZERO, t2.ONE, t2.ZERO), t2.blendColor(0, 0, 0, 0), t2.colorMask(true, true, true, true), t2.clearColor(0, 0, 0, 0), t2.depthMask(true), t2.depthFunc(t2.LESS), t2.clearDepth(1), t2.stencilMask(4294967295), t2.stencilFunc(t2.ALWAYS, 0, 4294967295), t2.stencilOp(t2.KEEP, t2.KEEP, t2.KEEP), t2.clearStencil(0), t2.cullFace(t2.BACK), t2.frontFace(t2.CCW), t2.polygonOffset(0, 0), t2.activeTexture(t2.TEXTURE0), t2.bindFramebuffer(t2.FRAMEBUFFER, null), true === i && (t2.bindFramebuffer(t2.DRAW_FRAMEBUFFER, null), t2.bindFramebuffer(t2.READ_FRAMEBUFFER, null)), t2.useProgram(null), t2.lineWidth(1), t2.scissor(0, 0, t2.canvas.width, t2.canvas.height), t2.viewport(0, 0, t2.canvas.width, t2.canvas.height), c2 = {}, B = null, z = {}, h2 = {}, u2 = /* @__PURE__ */ new WeakMap(), p2 = [], m = null, f = false, g = null, _ = null, v = null, x = null, y = null, S = null, b = null, E = new Kr(0, 0, 0), T = 0, w = false, A = null, R = null, C = null, I = null, U = null, k.set(0, 0, t2.canvas.width, t2.canvas.height), G.set(0, 0, t2.canvas.width, t2.canvas.height), r.reset(), s.reset(), a.reset();
    } };
  }
  function Vl(t2, e, n, i, r, s, a) {
    const o = r.isWebGL2, l2 = e.has("WEBGL_multisampled_render_to_texture") ? e.get("WEBGL_multisampled_render_to_texture") : null, c2 = "undefined" != typeof navigator && /OculusBrowser/g.test(navigator.userAgent), h2 = /* @__PURE__ */ new WeakMap();
    let u2;
    const d2 = /* @__PURE__ */ new WeakMap();
    let p2 = false;
    try {
      p2 = "undefined" != typeof OffscreenCanvas && null !== new OffscreenCanvas(1, 1).getContext("2d");
    } catch (t3) {
    }
    function m(t3, e2) {
      return p2 ? new OffscreenCanvas(t3, e2) : ai("canvas");
    }
    function f(t3, e2, n2, i2) {
      let r2 = 1;
      if ((t3.width > i2 || t3.height > i2) && (r2 = i2 / Math.max(t3.width, t3.height)), r2 < 1 || true === e2) {
        if ("undefined" != typeof HTMLImageElement && t3 instanceof HTMLImageElement || "undefined" != typeof HTMLCanvasElement && t3 instanceof HTMLCanvasElement || "undefined" != typeof ImageBitmap && t3 instanceof ImageBitmap) {
          const i3 = e2 ? Jn : Math.floor, s2 = i3(r2 * t3.width), a2 = i3(r2 * t3.height);
          void 0 === u2 && (u2 = m(s2, a2));
          const o2 = n2 ? m(s2, a2) : u2;
          o2.width = s2, o2.height = a2;
          return o2.getContext("2d").drawImage(t3, 0, 0, s2, a2), console.warn("THREE.WebGLRenderer: Texture has been resized from (" + t3.width + "x" + t3.height + ") to (" + s2 + "x" + a2 + ")."), o2;
        }
        return "data" in t3 && console.warn("THREE.WebGLRenderer: Image in DataTexture is too big (" + t3.width + "x" + t3.height + ")."), t3;
      }
      return t3;
    }
    function g(t3) {
      return Zn(t3.width) && Zn(t3.height);
    }
    function _(t3, e2) {
      return t3.generateMipmaps && e2 && t3.minFilter !== gt && t3.minFilter !== Mt;
    }
    function v(e2) {
      t2.generateMipmap(e2);
    }
    function x(n2, i2, r2, s2, a2 = false) {
      if (false === o) return i2;
      if (null !== n2) {
        if (void 0 !== t2[n2]) return t2[n2];
        console.warn("THREE.WebGLRenderer: Attempt to use non-existing WebGL internal format '" + n2 + "'");
      }
      let l3 = i2;
      if (i2 === t2.RED && (r2 === t2.FLOAT && (l3 = t2.R32F), r2 === t2.HALF_FLOAT && (l3 = t2.R16F), r2 === t2.UNSIGNED_BYTE && (l3 = t2.R8)), i2 === t2.RED_INTEGER && (r2 === t2.UNSIGNED_BYTE && (l3 = t2.R8UI), r2 === t2.UNSIGNED_SHORT && (l3 = t2.R16UI), r2 === t2.UNSIGNED_INT && (l3 = t2.R32UI), r2 === t2.BYTE && (l3 = t2.R8I), r2 === t2.SHORT && (l3 = t2.R16I), r2 === t2.INT && (l3 = t2.R32I)), i2 === t2.RG && (r2 === t2.FLOAT && (l3 = t2.RG32F), r2 === t2.HALF_FLOAT && (l3 = t2.RG16F), r2 === t2.UNSIGNED_BYTE && (l3 = t2.RG8)), i2 === t2.RGBA) {
        const e2 = a2 ? Ke : mi.getTransfer(s2);
        r2 === t2.FLOAT && (l3 = t2.RGBA32F), r2 === t2.HALF_FLOAT && (l3 = t2.RGBA16F), r2 === t2.UNSIGNED_BYTE && (l3 = e2 === $e ? t2.SRGB8_ALPHA8 : t2.RGBA8), r2 === t2.UNSIGNED_SHORT_4_4_4_4 && (l3 = t2.RGBA4), r2 === t2.UNSIGNED_SHORT_5_5_5_1 && (l3 = t2.RGB5_A1);
      }
      return l3 !== t2.R16F && l3 !== t2.R32F && l3 !== t2.RG16F && l3 !== t2.RG32F && l3 !== t2.RGBA16F && l3 !== t2.RGBA32F || e.get("EXT_color_buffer_float"), l3;
    }
    function y(t3, e2, n2) {
      return true === _(t3, n2) || t3.isFramebufferTexture && t3.minFilter !== gt && t3.minFilter !== Mt ? Math.log2(Math.max(e2.width, e2.height)) + 1 : void 0 !== t3.mipmaps && t3.mipmaps.length > 0 ? t3.mipmaps.length : t3.isCompressedTexture && Array.isArray(t3.image) ? e2.mipmaps.length : 1;
    }
    function M2(e2) {
      return e2 === gt || e2 === _t || e2 === xt ? t2.NEAREST : t2.LINEAR;
    }
    function S(t3) {
      const e2 = t3.target;
      e2.removeEventListener("dispose", S), function(t4) {
        const e3 = i.get(t4);
        if (void 0 === e3.__webglInit) return;
        const n2 = t4.source, r2 = d2.get(n2);
        if (r2) {
          const i2 = r2[e3.__cacheKey];
          i2.usedTimes--, 0 === i2.usedTimes && E(t4), 0 === Object.keys(r2).length && d2.delete(n2);
        }
        i.remove(t4);
      }(e2), e2.isVideoTexture && h2.delete(e2);
    }
    function b(e2) {
      const n2 = e2.target;
      n2.removeEventListener("dispose", b), function(e3) {
        const n3 = e3.texture, r2 = i.get(e3), s2 = i.get(n3);
        void 0 !== s2.__webglTexture && (t2.deleteTexture(s2.__webglTexture), a.memory.textures--);
        e3.depthTexture && e3.depthTexture.dispose();
        if (e3.isWebGLCubeRenderTarget) for (let e4 = 0; e4 < 6; e4++) {
          if (Array.isArray(r2.__webglFramebuffer[e4])) for (let n4 = 0; n4 < r2.__webglFramebuffer[e4].length; n4++) t2.deleteFramebuffer(r2.__webglFramebuffer[e4][n4]);
          else t2.deleteFramebuffer(r2.__webglFramebuffer[e4]);
          r2.__webglDepthbuffer && t2.deleteRenderbuffer(r2.__webglDepthbuffer[e4]);
        }
        else {
          if (Array.isArray(r2.__webglFramebuffer)) for (let e4 = 0; e4 < r2.__webglFramebuffer.length; e4++) t2.deleteFramebuffer(r2.__webglFramebuffer[e4]);
          else t2.deleteFramebuffer(r2.__webglFramebuffer);
          if (r2.__webglDepthbuffer && t2.deleteRenderbuffer(r2.__webglDepthbuffer), r2.__webglMultisampledFramebuffer && t2.deleteFramebuffer(r2.__webglMultisampledFramebuffer), r2.__webglColorRenderbuffer) for (let e4 = 0; e4 < r2.__webglColorRenderbuffer.length; e4++) r2.__webglColorRenderbuffer[e4] && t2.deleteRenderbuffer(r2.__webglColorRenderbuffer[e4]);
          r2.__webglDepthRenderbuffer && t2.deleteRenderbuffer(r2.__webglDepthRenderbuffer);
        }
        if (e3.isWebGLMultipleRenderTargets) for (let e4 = 0, r3 = n3.length; e4 < r3; e4++) {
          const r4 = i.get(n3[e4]);
          r4.__webglTexture && (t2.deleteTexture(r4.__webglTexture), a.memory.textures--), i.remove(n3[e4]);
        }
        i.remove(n3), i.remove(e3);
      }(n2);
    }
    function E(e2) {
      const n2 = i.get(e2);
      t2.deleteTexture(n2.__webglTexture);
      const r2 = e2.source;
      delete d2.get(r2)[n2.__cacheKey], a.memory.textures--;
    }
    let T = 0;
    function w(e2, r2) {
      const s2 = i.get(e2);
      if (e2.isVideoTexture && function(t3) {
        const e3 = a.render.frame;
        h2.get(t3) !== e3 && (h2.set(t3, e3), t3.update());
      }(e2), false === e2.isRenderTargetTexture && e2.version > 0 && s2.__version !== e2.version) {
        const t3 = e2.image;
        if (null === t3) console.warn("THREE.WebGLRenderer: Texture marked for update but no image data found.");
        else {
          if (false !== t3.complete) return void I(s2, e2, r2);
          console.warn("THREE.WebGLRenderer: Texture marked for update but image is incomplete");
        }
      }
      n.bindTexture(t2.TEXTURE_2D, s2.__webglTexture, t2.TEXTURE0 + r2);
    }
    const A = { [pt]: t2.REPEAT, [mt]: t2.CLAMP_TO_EDGE, [ft]: t2.MIRRORED_REPEAT }, R = { [gt]: t2.NEAREST, [_t]: t2.NEAREST_MIPMAP_NEAREST, [xt]: t2.NEAREST_MIPMAP_LINEAR, [Mt]: t2.LINEAR, [St]: t2.LINEAR_MIPMAP_NEAREST, [Et]: t2.LINEAR_MIPMAP_LINEAR }, C = { 512: t2.NEVER, 519: t2.ALWAYS, 513: t2.LESS, 515: t2.LEQUAL, 514: t2.EQUAL, 518: t2.GEQUAL, 516: t2.GREATER, 517: t2.NOTEQUAL };
    function P2(n2, s2, a2) {
      if (a2 ? (t2.texParameteri(n2, t2.TEXTURE_WRAP_S, A[s2.wrapS]), t2.texParameteri(n2, t2.TEXTURE_WRAP_T, A[s2.wrapT]), n2 !== t2.TEXTURE_3D && n2 !== t2.TEXTURE_2D_ARRAY || t2.texParameteri(n2, t2.TEXTURE_WRAP_R, A[s2.wrapR]), t2.texParameteri(n2, t2.TEXTURE_MAG_FILTER, R[s2.magFilter]), t2.texParameteri(n2, t2.TEXTURE_MIN_FILTER, R[s2.minFilter])) : (t2.texParameteri(n2, t2.TEXTURE_WRAP_S, t2.CLAMP_TO_EDGE), t2.texParameteri(n2, t2.TEXTURE_WRAP_T, t2.CLAMP_TO_EDGE), n2 !== t2.TEXTURE_3D && n2 !== t2.TEXTURE_2D_ARRAY || t2.texParameteri(n2, t2.TEXTURE_WRAP_R, t2.CLAMP_TO_EDGE), s2.wrapS === mt && s2.wrapT === mt || console.warn("THREE.WebGLRenderer: Texture is not power of two. Texture.wrapS and Texture.wrapT should be set to THREE.ClampToEdgeWrapping."), t2.texParameteri(n2, t2.TEXTURE_MAG_FILTER, M2(s2.magFilter)), t2.texParameteri(n2, t2.TEXTURE_MIN_FILTER, M2(s2.minFilter)), s2.minFilter !== gt && s2.minFilter !== Mt && console.warn("THREE.WebGLRenderer: Texture is not power of two. Texture.minFilter should be set to THREE.NearestFilter or THREE.LinearFilter.")), s2.compareFunction && (t2.texParameteri(n2, t2.TEXTURE_COMPARE_MODE, t2.COMPARE_REF_TO_TEXTURE), t2.texParameteri(n2, t2.TEXTURE_COMPARE_FUNC, C[s2.compareFunction])), true === e.has("EXT_texture_filter_anisotropic")) {
        const a3 = e.get("EXT_texture_filter_anisotropic");
        if (s2.magFilter === gt) return;
        if (s2.minFilter !== xt && s2.minFilter !== Et) return;
        if (s2.type === It && false === e.has("OES_texture_float_linear")) return;
        if (false === o && s2.type === Ut && false === e.has("OES_texture_half_float_linear")) return;
        (s2.anisotropy > 1 || i.get(s2).__currentAnisotropy) && (t2.texParameterf(n2, a3.TEXTURE_MAX_ANISOTROPY_EXT, Math.min(s2.anisotropy, r.getMaxAnisotropy())), i.get(s2).__currentAnisotropy = s2.anisotropy);
      }
    }
    function L2(e2, n2) {
      let i2 = false;
      void 0 === e2.__webglInit && (e2.__webglInit = true, n2.addEventListener("dispose", S));
      const r2 = n2.source;
      let s2 = d2.get(r2);
      void 0 === s2 && (s2 = {}, d2.set(r2, s2));
      const o2 = function(t3) {
        const e3 = [];
        return e3.push(t3.wrapS), e3.push(t3.wrapT), e3.push(t3.wrapR || 0), e3.push(t3.magFilter), e3.push(t3.minFilter), e3.push(t3.anisotropy), e3.push(t3.internalFormat), e3.push(t3.format), e3.push(t3.type), e3.push(t3.generateMipmaps), e3.push(t3.premultiplyAlpha), e3.push(t3.flipY), e3.push(t3.unpackAlignment), e3.push(t3.colorSpace), e3.join();
      }(n2);
      if (o2 !== e2.__cacheKey) {
        void 0 === s2[o2] && (s2[o2] = { texture: t2.createTexture(), usedTimes: 0 }, a.memory.textures++, i2 = true), s2[o2].usedTimes++;
        const r3 = s2[e2.__cacheKey];
        void 0 !== r3 && (s2[e2.__cacheKey].usedTimes--, 0 === r3.usedTimes && E(n2)), e2.__cacheKey = o2, e2.__webglTexture = s2[o2].texture;
      }
      return i2;
    }
    function I(e2, a2, l3) {
      let c3 = t2.TEXTURE_2D;
      (a2.isDataArrayTexture || a2.isCompressedArrayTexture) && (c3 = t2.TEXTURE_2D_ARRAY), a2.isData3DTexture && (c3 = t2.TEXTURE_3D);
      const h3 = L2(e2, a2), u3 = a2.source;
      n.bindTexture(c3, e2.__webglTexture, t2.TEXTURE0 + l3);
      const d3 = i.get(u3);
      if (u3.version !== d3.__version || true === h3) {
        n.activeTexture(t2.TEXTURE0 + l3);
        const e3 = mi.getPrimaries(mi.workingColorSpace), i2 = a2.colorSpace === je ? null : mi.getPrimaries(a2.colorSpace), p3 = a2.colorSpace === je || e3 === i2 ? t2.NONE : t2.BROWSER_DEFAULT_WEBGL;
        t2.pixelStorei(t2.UNPACK_FLIP_Y_WEBGL, a2.flipY), t2.pixelStorei(t2.UNPACK_PREMULTIPLY_ALPHA_WEBGL, a2.premultiplyAlpha), t2.pixelStorei(t2.UNPACK_ALIGNMENT, a2.unpackAlignment), t2.pixelStorei(t2.UNPACK_COLORSPACE_CONVERSION_WEBGL, p3);
        const m2 = function(t3) {
          return !o && (t3.wrapS !== mt || t3.wrapT !== mt || t3.minFilter !== gt && t3.minFilter !== Mt);
        }(a2) && false === g(a2.image);
        let M3 = f(a2.image, m2, false, r.maxTextureSize);
        M3 = B(a2, M3);
        const S2 = g(M3) || o, b2 = s.convert(a2.format, a2.colorSpace);
        let E2, T2 = s.convert(a2.type), w2 = x(a2.internalFormat, b2, T2, a2.colorSpace, a2.isVideoTexture);
        P2(c3, a2, S2);
        const A2 = a2.mipmaps, R2 = o && true !== a2.isVideoTexture && w2 !== ne, C2 = void 0 === d3.__version || true === h3, L3 = y(a2, M3, S2);
        if (a2.isDepthTexture) w2 = t2.DEPTH_COMPONENT, o ? w2 = a2.type === It ? t2.DEPTH_COMPONENT32F : a2.type === Lt ? t2.DEPTH_COMPONENT24 : a2.type === Ot ? t2.DEPTH24_STENCIL8 : t2.DEPTH_COMPONENT16 : a2.type === It && console.error("WebGLRenderer: Floating point depth texture requires WebGL2."), a2.format === Vt && w2 === t2.DEPTH_COMPONENT && a2.type !== Ct && a2.type !== Lt && (console.warn("THREE.WebGLRenderer: Use UnsignedShortType or UnsignedIntType for DepthFormat DepthTexture."), a2.type = Lt, T2 = s.convert(a2.type)), a2.format === kt && w2 === t2.DEPTH_COMPONENT && (w2 = t2.DEPTH_STENCIL, a2.type !== Ot && (console.warn("THREE.WebGLRenderer: Use UnsignedInt248Type for DepthStencilFormat DepthTexture."), a2.type = Ot, T2 = s.convert(a2.type))), C2 && (R2 ? n.texStorage2D(t2.TEXTURE_2D, 1, w2, M3.width, M3.height) : n.texImage2D(t2.TEXTURE_2D, 0, w2, M3.width, M3.height, 0, b2, T2, null));
        else if (a2.isDataTexture) if (A2.length > 0 && S2) {
          R2 && C2 && n.texStorage2D(t2.TEXTURE_2D, L3, w2, A2[0].width, A2[0].height);
          for (let e4 = 0, i3 = A2.length; e4 < i3; e4++) E2 = A2[e4], R2 ? n.texSubImage2D(t2.TEXTURE_2D, e4, 0, 0, E2.width, E2.height, b2, T2, E2.data) : n.texImage2D(t2.TEXTURE_2D, e4, w2, E2.width, E2.height, 0, b2, T2, E2.data);
          a2.generateMipmaps = false;
        } else R2 ? (C2 && n.texStorage2D(t2.TEXTURE_2D, L3, w2, M3.width, M3.height), n.texSubImage2D(t2.TEXTURE_2D, 0, 0, 0, M3.width, M3.height, b2, T2, M3.data)) : n.texImage2D(t2.TEXTURE_2D, 0, w2, M3.width, M3.height, 0, b2, T2, M3.data);
        else if (a2.isCompressedTexture) if (a2.isCompressedArrayTexture) {
          R2 && C2 && n.texStorage3D(t2.TEXTURE_2D_ARRAY, L3, w2, A2[0].width, A2[0].height, M3.depth);
          for (let e4 = 0, i3 = A2.length; e4 < i3; e4++) E2 = A2[e4], a2.format !== Bt ? null !== b2 ? R2 ? n.compressedTexSubImage3D(t2.TEXTURE_2D_ARRAY, e4, 0, 0, 0, E2.width, E2.height, M3.depth, b2, E2.data, 0, 0) : n.compressedTexImage3D(t2.TEXTURE_2D_ARRAY, e4, w2, E2.width, E2.height, M3.depth, 0, E2.data, 0, 0) : console.warn("THREE.WebGLRenderer: Attempt to load unsupported compressed texture format in .uploadTexture()") : R2 ? n.texSubImage3D(t2.TEXTURE_2D_ARRAY, e4, 0, 0, 0, E2.width, E2.height, M3.depth, b2, T2, E2.data) : n.texImage3D(t2.TEXTURE_2D_ARRAY, e4, w2, E2.width, E2.height, M3.depth, 0, b2, T2, E2.data);
        } else {
          R2 && C2 && n.texStorage2D(t2.TEXTURE_2D, L3, w2, A2[0].width, A2[0].height);
          for (let e4 = 0, i3 = A2.length; e4 < i3; e4++) E2 = A2[e4], a2.format !== Bt ? null !== b2 ? R2 ? n.compressedTexSubImage2D(t2.TEXTURE_2D, e4, 0, 0, E2.width, E2.height, b2, E2.data) : n.compressedTexImage2D(t2.TEXTURE_2D, e4, w2, E2.width, E2.height, 0, E2.data) : console.warn("THREE.WebGLRenderer: Attempt to load unsupported compressed texture format in .uploadTexture()") : R2 ? n.texSubImage2D(t2.TEXTURE_2D, e4, 0, 0, E2.width, E2.height, b2, T2, E2.data) : n.texImage2D(t2.TEXTURE_2D, e4, w2, E2.width, E2.height, 0, b2, T2, E2.data);
        }
        else if (a2.isDataArrayTexture) R2 ? (C2 && n.texStorage3D(t2.TEXTURE_2D_ARRAY, L3, w2, M3.width, M3.height, M3.depth), n.texSubImage3D(t2.TEXTURE_2D_ARRAY, 0, 0, 0, 0, M3.width, M3.height, M3.depth, b2, T2, M3.data)) : n.texImage3D(t2.TEXTURE_2D_ARRAY, 0, w2, M3.width, M3.height, M3.depth, 0, b2, T2, M3.data);
        else if (a2.isData3DTexture) R2 ? (C2 && n.texStorage3D(t2.TEXTURE_3D, L3, w2, M3.width, M3.height, M3.depth), n.texSubImage3D(t2.TEXTURE_3D, 0, 0, 0, 0, M3.width, M3.height, M3.depth, b2, T2, M3.data)) : n.texImage3D(t2.TEXTURE_3D, 0, w2, M3.width, M3.height, M3.depth, 0, b2, T2, M3.data);
        else if (a2.isFramebufferTexture) {
          if (C2) if (R2) n.texStorage2D(t2.TEXTURE_2D, L3, w2, M3.width, M3.height);
          else {
            let e4 = M3.width, i3 = M3.height;
            for (let r2 = 0; r2 < L3; r2++) n.texImage2D(t2.TEXTURE_2D, r2, w2, e4, i3, 0, b2, T2, null), e4 >>= 1, i3 >>= 1;
          }
        } else if (A2.length > 0 && S2) {
          R2 && C2 && n.texStorage2D(t2.TEXTURE_2D, L3, w2, A2[0].width, A2[0].height);
          for (let e4 = 0, i3 = A2.length; e4 < i3; e4++) E2 = A2[e4], R2 ? n.texSubImage2D(t2.TEXTURE_2D, e4, 0, 0, b2, T2, E2) : n.texImage2D(t2.TEXTURE_2D, e4, w2, b2, T2, E2);
          a2.generateMipmaps = false;
        } else R2 ? (C2 && n.texStorage2D(t2.TEXTURE_2D, L3, w2, M3.width, M3.height), n.texSubImage2D(t2.TEXTURE_2D, 0, 0, 0, b2, T2, M3)) : n.texImage2D(t2.TEXTURE_2D, 0, w2, b2, T2, M3);
        _(a2, S2) && v(c3), d3.__version = u3.version, a2.onUpdate && a2.onUpdate(a2);
      }
      e2.__version = a2.version;
    }
    function U(e2, r2, a2, o2, c3, h3) {
      const u3 = s.convert(a2.format, a2.colorSpace), d3 = s.convert(a2.type), p3 = x(a2.internalFormat, u3, d3, a2.colorSpace);
      if (!i.get(r2).__hasExternalTextures) {
        const e3 = Math.max(1, r2.width >> h3), i2 = Math.max(1, r2.height >> h3);
        c3 === t2.TEXTURE_3D || c3 === t2.TEXTURE_2D_ARRAY ? n.texImage3D(c3, h3, p3, e3, i2, r2.depth, 0, u3, d3, null) : n.texImage2D(c3, h3, p3, e3, i2, 0, u3, d3, null);
      }
      n.bindFramebuffer(t2.FRAMEBUFFER, e2), F(r2) ? l2.framebufferTexture2DMultisampleEXT(t2.FRAMEBUFFER, o2, c3, i.get(a2).__webglTexture, 0, O(r2)) : (c3 === t2.TEXTURE_2D || c3 >= t2.TEXTURE_CUBE_MAP_POSITIVE_X && c3 <= t2.TEXTURE_CUBE_MAP_NEGATIVE_Z) && t2.framebufferTexture2D(t2.FRAMEBUFFER, o2, c3, i.get(a2).__webglTexture, h3), n.bindFramebuffer(t2.FRAMEBUFFER, null);
    }
    function N(e2, n2, i2) {
      if (t2.bindRenderbuffer(t2.RENDERBUFFER, e2), n2.depthBuffer && !n2.stencilBuffer) {
        let r2 = true === o ? t2.DEPTH_COMPONENT24 : t2.DEPTH_COMPONENT16;
        if (i2 || F(n2)) {
          const e3 = n2.depthTexture;
          e3 && e3.isDepthTexture && (e3.type === It ? r2 = t2.DEPTH_COMPONENT32F : e3.type === Lt && (r2 = t2.DEPTH_COMPONENT24));
          const i3 = O(n2);
          F(n2) ? l2.renderbufferStorageMultisampleEXT(t2.RENDERBUFFER, i3, r2, n2.width, n2.height) : t2.renderbufferStorageMultisample(t2.RENDERBUFFER, i3, r2, n2.width, n2.height);
        } else t2.renderbufferStorage(t2.RENDERBUFFER, r2, n2.width, n2.height);
        t2.framebufferRenderbuffer(t2.FRAMEBUFFER, t2.DEPTH_ATTACHMENT, t2.RENDERBUFFER, e2);
      } else if (n2.depthBuffer && n2.stencilBuffer) {
        const r2 = O(n2);
        i2 && false === F(n2) ? t2.renderbufferStorageMultisample(t2.RENDERBUFFER, r2, t2.DEPTH24_STENCIL8, n2.width, n2.height) : F(n2) ? l2.renderbufferStorageMultisampleEXT(t2.RENDERBUFFER, r2, t2.DEPTH24_STENCIL8, n2.width, n2.height) : t2.renderbufferStorage(t2.RENDERBUFFER, t2.DEPTH_STENCIL, n2.width, n2.height), t2.framebufferRenderbuffer(t2.FRAMEBUFFER, t2.DEPTH_STENCIL_ATTACHMENT, t2.RENDERBUFFER, e2);
      } else {
        const e3 = true === n2.isWebGLMultipleRenderTargets ? n2.texture : [n2.texture];
        for (let r2 = 0; r2 < e3.length; r2++) {
          const a2 = e3[r2], o2 = s.convert(a2.format, a2.colorSpace), c3 = s.convert(a2.type), h3 = x(a2.internalFormat, o2, c3, a2.colorSpace), u3 = O(n2);
          i2 && false === F(n2) ? t2.renderbufferStorageMultisample(t2.RENDERBUFFER, u3, h3, n2.width, n2.height) : F(n2) ? l2.renderbufferStorageMultisampleEXT(t2.RENDERBUFFER, u3, h3, n2.width, n2.height) : t2.renderbufferStorage(t2.RENDERBUFFER, h3, n2.width, n2.height);
        }
      }
      t2.bindRenderbuffer(t2.RENDERBUFFER, null);
    }
    function D(e2) {
      const r2 = i.get(e2), s2 = true === e2.isWebGLCubeRenderTarget;
      if (e2.depthTexture && !r2.__autoAllocateDepthBuffer) {
        if (s2) throw new Error("target.depthTexture not supported in Cube render targets");
        !function(e3, r3) {
          if (r3 && r3.isWebGLCubeRenderTarget) throw new Error("Depth Texture with cube render targets is not supported");
          if (n.bindFramebuffer(t2.FRAMEBUFFER, e3), !r3.depthTexture || !r3.depthTexture.isDepthTexture) throw new Error("renderTarget.depthTexture must be an instance of THREE.DepthTexture");
          i.get(r3.depthTexture).__webglTexture && r3.depthTexture.image.width === r3.width && r3.depthTexture.image.height === r3.height || (r3.depthTexture.image.width = r3.width, r3.depthTexture.image.height = r3.height, r3.depthTexture.needsUpdate = true), w(r3.depthTexture, 0);
          const s3 = i.get(r3.depthTexture).__webglTexture, a2 = O(r3);
          if (r3.depthTexture.format === Vt) F(r3) ? l2.framebufferTexture2DMultisampleEXT(t2.FRAMEBUFFER, t2.DEPTH_ATTACHMENT, t2.TEXTURE_2D, s3, 0, a2) : t2.framebufferTexture2D(t2.FRAMEBUFFER, t2.DEPTH_ATTACHMENT, t2.TEXTURE_2D, s3, 0);
          else {
            if (r3.depthTexture.format !== kt) throw new Error("Unknown depthTexture format");
            F(r3) ? l2.framebufferTexture2DMultisampleEXT(t2.FRAMEBUFFER, t2.DEPTH_STENCIL_ATTACHMENT, t2.TEXTURE_2D, s3, 0, a2) : t2.framebufferTexture2D(t2.FRAMEBUFFER, t2.DEPTH_STENCIL_ATTACHMENT, t2.TEXTURE_2D, s3, 0);
          }
        }(r2.__webglFramebuffer, e2);
      } else if (s2) {
        r2.__webglDepthbuffer = [];
        for (let i2 = 0; i2 < 6; i2++) n.bindFramebuffer(t2.FRAMEBUFFER, r2.__webglFramebuffer[i2]), r2.__webglDepthbuffer[i2] = t2.createRenderbuffer(), N(r2.__webglDepthbuffer[i2], e2, false);
      } else n.bindFramebuffer(t2.FRAMEBUFFER, r2.__webglFramebuffer), r2.__webglDepthbuffer = t2.createRenderbuffer(), N(r2.__webglDepthbuffer, e2, false);
      n.bindFramebuffer(t2.FRAMEBUFFER, null);
    }
    function O(t3) {
      return Math.min(r.maxSamples, t3.samples);
    }
    function F(t3) {
      const n2 = i.get(t3);
      return o && t3.samples > 0 && true === e.has("WEBGL_multisampled_render_to_texture") && false !== n2.__useRenderToTexture;
    }
    function B(t3, n2) {
      const i2 = t3.colorSpace, r2 = t3.format, s2 = t3.type;
      return true === t3.isCompressedTexture || true === t3.isVideoTexture || t3.format === Fn || i2 !== Ye && i2 !== je && (mi.getTransfer(i2) === $e ? false === o ? true === e.has("EXT_sRGB") && r2 === Bt ? (t3.format = Fn, t3.minFilter = Mt, t3.generateMipmaps = false) : n2 = vi.sRGBToLinear(n2) : r2 === Bt && s2 === wt || console.warn("THREE.WebGLTextures: sRGB encoded textures have to use RGBAFormat and UnsignedByteType.") : console.error("THREE.WebGLTextures: Unsupported texture color space:", i2)), n2;
    }
    this.allocateTextureUnit = function() {
      const t3 = T;
      return t3 >= r.maxTextures && console.warn("THREE.WebGLTextures: Trying to use " + t3 + " texture units while this GPU supports only " + r.maxTextures), T += 1, t3;
    }, this.resetTextureUnits = function() {
      T = 0;
    }, this.setTexture2D = w, this.setTexture2DArray = function(e2, r2) {
      const s2 = i.get(e2);
      e2.version > 0 && s2.__version !== e2.version ? I(s2, e2, r2) : n.bindTexture(t2.TEXTURE_2D_ARRAY, s2.__webglTexture, t2.TEXTURE0 + r2);
    }, this.setTexture3D = function(e2, r2) {
      const s2 = i.get(e2);
      e2.version > 0 && s2.__version !== e2.version ? I(s2, e2, r2) : n.bindTexture(t2.TEXTURE_3D, s2.__webglTexture, t2.TEXTURE0 + r2);
    }, this.setTextureCube = function(e2, a2) {
      const l3 = i.get(e2);
      e2.version > 0 && l3.__version !== e2.version ? function(e3, a3, l4) {
        if (6 !== a3.image.length) return;
        const c3 = L2(e3, a3), h3 = a3.source;
        n.bindTexture(t2.TEXTURE_CUBE_MAP, e3.__webglTexture, t2.TEXTURE0 + l4);
        const u3 = i.get(h3);
        if (h3.version !== u3.__version || true === c3) {
          n.activeTexture(t2.TEXTURE0 + l4);
          const e4 = mi.getPrimaries(mi.workingColorSpace), i2 = a3.colorSpace === je ? null : mi.getPrimaries(a3.colorSpace), d3 = a3.colorSpace === je || e4 === i2 ? t2.NONE : t2.BROWSER_DEFAULT_WEBGL;
          t2.pixelStorei(t2.UNPACK_FLIP_Y_WEBGL, a3.flipY), t2.pixelStorei(t2.UNPACK_PREMULTIPLY_ALPHA_WEBGL, a3.premultiplyAlpha), t2.pixelStorei(t2.UNPACK_ALIGNMENT, a3.unpackAlignment), t2.pixelStorei(t2.UNPACK_COLORSPACE_CONVERSION_WEBGL, d3);
          const p3 = a3.isCompressedTexture || a3.image[0].isCompressedTexture, m2 = a3.image[0] && a3.image[0].isDataTexture, M3 = [];
          for (let t3 = 0; t3 < 6; t3++) M3[t3] = p3 || m2 ? m2 ? a3.image[t3].image : a3.image[t3] : f(a3.image[t3], false, true, r.maxCubemapSize), M3[t3] = B(a3, M3[t3]);
          const S2 = M3[0], b2 = g(S2) || o, E2 = s.convert(a3.format, a3.colorSpace), T2 = s.convert(a3.type), w2 = x(a3.internalFormat, E2, T2, a3.colorSpace), A2 = o && true !== a3.isVideoTexture, R2 = void 0 === u3.__version || true === c3;
          let C2, L3 = y(a3, S2, b2);
          if (P2(t2.TEXTURE_CUBE_MAP, a3, b2), p3) {
            A2 && R2 && n.texStorage2D(t2.TEXTURE_CUBE_MAP, L3, w2, S2.width, S2.height);
            for (let e5 = 0; e5 < 6; e5++) {
              C2 = M3[e5].mipmaps;
              for (let i3 = 0; i3 < C2.length; i3++) {
                const r2 = C2[i3];
                a3.format !== Bt ? null !== E2 ? A2 ? n.compressedTexSubImage2D(t2.TEXTURE_CUBE_MAP_POSITIVE_X + e5, i3, 0, 0, r2.width, r2.height, E2, r2.data) : n.compressedTexImage2D(t2.TEXTURE_CUBE_MAP_POSITIVE_X + e5, i3, w2, r2.width, r2.height, 0, r2.data) : console.warn("THREE.WebGLRenderer: Attempt to load unsupported compressed texture format in .setTextureCube()") : A2 ? n.texSubImage2D(t2.TEXTURE_CUBE_MAP_POSITIVE_X + e5, i3, 0, 0, r2.width, r2.height, E2, T2, r2.data) : n.texImage2D(t2.TEXTURE_CUBE_MAP_POSITIVE_X + e5, i3, w2, r2.width, r2.height, 0, E2, T2, r2.data);
              }
            }
          } else {
            C2 = a3.mipmaps, A2 && R2 && (C2.length > 0 && L3++, n.texStorage2D(t2.TEXTURE_CUBE_MAP, L3, w2, M3[0].width, M3[0].height));
            for (let e5 = 0; e5 < 6; e5++) if (m2) {
              A2 ? n.texSubImage2D(t2.TEXTURE_CUBE_MAP_POSITIVE_X + e5, 0, 0, 0, M3[e5].width, M3[e5].height, E2, T2, M3[e5].data) : n.texImage2D(t2.TEXTURE_CUBE_MAP_POSITIVE_X + e5, 0, w2, M3[e5].width, M3[e5].height, 0, E2, T2, M3[e5].data);
              for (let i3 = 0; i3 < C2.length; i3++) {
                const r2 = C2[i3].image[e5].image;
                A2 ? n.texSubImage2D(t2.TEXTURE_CUBE_MAP_POSITIVE_X + e5, i3 + 1, 0, 0, r2.width, r2.height, E2, T2, r2.data) : n.texImage2D(t2.TEXTURE_CUBE_MAP_POSITIVE_X + e5, i3 + 1, w2, r2.width, r2.height, 0, E2, T2, r2.data);
              }
            } else {
              A2 ? n.texSubImage2D(t2.TEXTURE_CUBE_MAP_POSITIVE_X + e5, 0, 0, 0, E2, T2, M3[e5]) : n.texImage2D(t2.TEXTURE_CUBE_MAP_POSITIVE_X + e5, 0, w2, E2, T2, M3[e5]);
              for (let i3 = 0; i3 < C2.length; i3++) {
                const r2 = C2[i3];
                A2 ? n.texSubImage2D(t2.TEXTURE_CUBE_MAP_POSITIVE_X + e5, i3 + 1, 0, 0, E2, T2, r2.image[e5]) : n.texImage2D(t2.TEXTURE_CUBE_MAP_POSITIVE_X + e5, i3 + 1, w2, E2, T2, r2.image[e5]);
              }
            }
          }
          _(a3, b2) && v(t2.TEXTURE_CUBE_MAP), u3.__version = h3.version, a3.onUpdate && a3.onUpdate(a3);
        }
        e3.__version = a3.version;
      }(l3, e2, a2) : n.bindTexture(t2.TEXTURE_CUBE_MAP, l3.__webglTexture, t2.TEXTURE0 + a2);
    }, this.rebindTextures = function(e2, n2, r2) {
      const s2 = i.get(e2);
      void 0 !== n2 && U(s2.__webglFramebuffer, e2, e2.texture, t2.COLOR_ATTACHMENT0, t2.TEXTURE_2D, 0), void 0 !== r2 && D(e2);
    }, this.setupRenderTarget = function(e2) {
      const l3 = e2.texture, c3 = i.get(e2), h3 = i.get(l3);
      e2.addEventListener("dispose", b), true !== e2.isWebGLMultipleRenderTargets && (void 0 === h3.__webglTexture && (h3.__webglTexture = t2.createTexture()), h3.__version = l3.version, a.memory.textures++);
      const u3 = true === e2.isWebGLCubeRenderTarget, d3 = true === e2.isWebGLMultipleRenderTargets, p3 = g(e2) || o;
      if (u3) {
        c3.__webglFramebuffer = [];
        for (let e3 = 0; e3 < 6; e3++) if (o && l3.mipmaps && l3.mipmaps.length > 0) {
          c3.__webglFramebuffer[e3] = [];
          for (let n2 = 0; n2 < l3.mipmaps.length; n2++) c3.__webglFramebuffer[e3][n2] = t2.createFramebuffer();
        } else c3.__webglFramebuffer[e3] = t2.createFramebuffer();
      } else {
        if (o && l3.mipmaps && l3.mipmaps.length > 0) {
          c3.__webglFramebuffer = [];
          for (let e3 = 0; e3 < l3.mipmaps.length; e3++) c3.__webglFramebuffer[e3] = t2.createFramebuffer();
        } else c3.__webglFramebuffer = t2.createFramebuffer();
        if (d3) if (r.drawBuffers) {
          const n2 = e2.texture;
          for (let e3 = 0, r2 = n2.length; e3 < r2; e3++) {
            const r3 = i.get(n2[e3]);
            void 0 === r3.__webglTexture && (r3.__webglTexture = t2.createTexture(), a.memory.textures++);
          }
        } else console.warn("THREE.WebGLRenderer: WebGLMultipleRenderTargets can only be used with WebGL2 or WEBGL_draw_buffers extension.");
        if (o && e2.samples > 0 && false === F(e2)) {
          const i2 = d3 ? l3 : [l3];
          c3.__webglMultisampledFramebuffer = t2.createFramebuffer(), c3.__webglColorRenderbuffer = [], n.bindFramebuffer(t2.FRAMEBUFFER, c3.__webglMultisampledFramebuffer);
          for (let n2 = 0; n2 < i2.length; n2++) {
            const r2 = i2[n2];
            c3.__webglColorRenderbuffer[n2] = t2.createRenderbuffer(), t2.bindRenderbuffer(t2.RENDERBUFFER, c3.__webglColorRenderbuffer[n2]);
            const a2 = s.convert(r2.format, r2.colorSpace), o2 = s.convert(r2.type), l4 = x(r2.internalFormat, a2, o2, r2.colorSpace, true === e2.isXRRenderTarget), h4 = O(e2);
            t2.renderbufferStorageMultisample(t2.RENDERBUFFER, h4, l4, e2.width, e2.height), t2.framebufferRenderbuffer(t2.FRAMEBUFFER, t2.COLOR_ATTACHMENT0 + n2, t2.RENDERBUFFER, c3.__webglColorRenderbuffer[n2]);
          }
          t2.bindRenderbuffer(t2.RENDERBUFFER, null), e2.depthBuffer && (c3.__webglDepthRenderbuffer = t2.createRenderbuffer(), N(c3.__webglDepthRenderbuffer, e2, true)), n.bindFramebuffer(t2.FRAMEBUFFER, null);
        }
      }
      if (u3) {
        n.bindTexture(t2.TEXTURE_CUBE_MAP, h3.__webglTexture), P2(t2.TEXTURE_CUBE_MAP, l3, p3);
        for (let n2 = 0; n2 < 6; n2++) if (o && l3.mipmaps && l3.mipmaps.length > 0) for (let i2 = 0; i2 < l3.mipmaps.length; i2++) U(c3.__webglFramebuffer[n2][i2], e2, l3, t2.COLOR_ATTACHMENT0, t2.TEXTURE_CUBE_MAP_POSITIVE_X + n2, i2);
        else U(c3.__webglFramebuffer[n2], e2, l3, t2.COLOR_ATTACHMENT0, t2.TEXTURE_CUBE_MAP_POSITIVE_X + n2, 0);
        _(l3, p3) && v(t2.TEXTURE_CUBE_MAP), n.unbindTexture();
      } else if (d3) {
        const r2 = e2.texture;
        for (let s2 = 0, a2 = r2.length; s2 < a2; s2++) {
          const a3 = r2[s2], o2 = i.get(a3);
          n.bindTexture(t2.TEXTURE_2D, o2.__webglTexture), P2(t2.TEXTURE_2D, a3, p3), U(c3.__webglFramebuffer, e2, a3, t2.COLOR_ATTACHMENT0 + s2, t2.TEXTURE_2D, 0), _(a3, p3) && v(t2.TEXTURE_2D);
        }
        n.unbindTexture();
      } else {
        let i2 = t2.TEXTURE_2D;
        if ((e2.isWebGL3DRenderTarget || e2.isWebGLArrayRenderTarget) && (o ? i2 = e2.isWebGL3DRenderTarget ? t2.TEXTURE_3D : t2.TEXTURE_2D_ARRAY : console.error("THREE.WebGLTextures: THREE.Data3DTexture and THREE.DataArrayTexture only supported with WebGL2.")), n.bindTexture(i2, h3.__webglTexture), P2(i2, l3, p3), o && l3.mipmaps && l3.mipmaps.length > 0) for (let n2 = 0; n2 < l3.mipmaps.length; n2++) U(c3.__webglFramebuffer[n2], e2, l3, t2.COLOR_ATTACHMENT0, i2, n2);
        else U(c3.__webglFramebuffer, e2, l3, t2.COLOR_ATTACHMENT0, i2, 0);
        _(l3, p3) && v(i2), n.unbindTexture();
      }
      e2.depthBuffer && D(e2);
    }, this.updateRenderTargetMipmap = function(e2) {
      const r2 = g(e2) || o, s2 = true === e2.isWebGLMultipleRenderTargets ? e2.texture : [e2.texture];
      for (let a2 = 0, o2 = s2.length; a2 < o2; a2++) {
        const o3 = s2[a2];
        if (_(o3, r2)) {
          const r3 = e2.isWebGLCubeRenderTarget ? t2.TEXTURE_CUBE_MAP : t2.TEXTURE_2D, s3 = i.get(o3).__webglTexture;
          n.bindTexture(r3, s3), v(r3), n.unbindTexture();
        }
      }
    }, this.updateMultisampleRenderTarget = function(e2) {
      if (o && e2.samples > 0 && false === F(e2)) {
        const r2 = e2.isWebGLMultipleRenderTargets ? e2.texture : [e2.texture], s2 = e2.width, a2 = e2.height;
        let o2 = t2.COLOR_BUFFER_BIT;
        const l3 = [], h3 = e2.stencilBuffer ? t2.DEPTH_STENCIL_ATTACHMENT : t2.DEPTH_ATTACHMENT, u3 = i.get(e2), d3 = true === e2.isWebGLMultipleRenderTargets;
        if (d3) for (let e3 = 0; e3 < r2.length; e3++) n.bindFramebuffer(t2.FRAMEBUFFER, u3.__webglMultisampledFramebuffer), t2.framebufferRenderbuffer(t2.FRAMEBUFFER, t2.COLOR_ATTACHMENT0 + e3, t2.RENDERBUFFER, null), n.bindFramebuffer(t2.FRAMEBUFFER, u3.__webglFramebuffer), t2.framebufferTexture2D(t2.DRAW_FRAMEBUFFER, t2.COLOR_ATTACHMENT0 + e3, t2.TEXTURE_2D, null, 0);
        n.bindFramebuffer(t2.READ_FRAMEBUFFER, u3.__webglMultisampledFramebuffer), n.bindFramebuffer(t2.DRAW_FRAMEBUFFER, u3.__webglFramebuffer);
        for (let n2 = 0; n2 < r2.length; n2++) {
          l3.push(t2.COLOR_ATTACHMENT0 + n2), e2.depthBuffer && l3.push(h3);
          const p3 = void 0 !== u3.__ignoreDepthValues && u3.__ignoreDepthValues;
          if (false === p3 && (e2.depthBuffer && (o2 |= t2.DEPTH_BUFFER_BIT), e2.stencilBuffer && (o2 |= t2.STENCIL_BUFFER_BIT)), d3 && t2.framebufferRenderbuffer(t2.READ_FRAMEBUFFER, t2.COLOR_ATTACHMENT0, t2.RENDERBUFFER, u3.__webglColorRenderbuffer[n2]), true === p3 && (t2.invalidateFramebuffer(t2.READ_FRAMEBUFFER, [h3]), t2.invalidateFramebuffer(t2.DRAW_FRAMEBUFFER, [h3])), d3) {
            const e3 = i.get(r2[n2]).__webglTexture;
            t2.framebufferTexture2D(t2.DRAW_FRAMEBUFFER, t2.COLOR_ATTACHMENT0, t2.TEXTURE_2D, e3, 0);
          }
          t2.blitFramebuffer(0, 0, s2, a2, 0, 0, s2, a2, o2, t2.NEAREST), c2 && t2.invalidateFramebuffer(t2.READ_FRAMEBUFFER, l3);
        }
        if (n.bindFramebuffer(t2.READ_FRAMEBUFFER, null), n.bindFramebuffer(t2.DRAW_FRAMEBUFFER, null), d3) for (let e3 = 0; e3 < r2.length; e3++) {
          n.bindFramebuffer(t2.FRAMEBUFFER, u3.__webglMultisampledFramebuffer), t2.framebufferRenderbuffer(t2.FRAMEBUFFER, t2.COLOR_ATTACHMENT0 + e3, t2.RENDERBUFFER, u3.__webglColorRenderbuffer[e3]);
          const s3 = i.get(r2[e3]).__webglTexture;
          n.bindFramebuffer(t2.FRAMEBUFFER, u3.__webglFramebuffer), t2.framebufferTexture2D(t2.DRAW_FRAMEBUFFER, t2.COLOR_ATTACHMENT0 + e3, t2.TEXTURE_2D, s3, 0);
        }
        n.bindFramebuffer(t2.DRAW_FRAMEBUFFER, u3.__webglMultisampledFramebuffer);
      }
    }, this.setupDepthRenderbuffer = D, this.setupFrameBufferTexture = U, this.useMultisampledRTT = F;
  }
  function kl(t2, e, n) {
    const i = n.isWebGL2;
    return { convert: function(n2, r = "") {
      let s;
      const a = mi.getTransfer(r);
      if (n2 === wt) return t2.UNSIGNED_BYTE;
      if (n2 === Nt) return t2.UNSIGNED_SHORT_4_4_4_4;
      if (n2 === Dt) return t2.UNSIGNED_SHORT_5_5_5_1;
      if (1010 === n2) return t2.BYTE;
      if (1011 === n2) return t2.SHORT;
      if (n2 === Ct) return t2.UNSIGNED_SHORT;
      if (n2 === Pt) return t2.INT;
      if (n2 === Lt) return t2.UNSIGNED_INT;
      if (n2 === It) return t2.FLOAT;
      if (n2 === Ut) return i ? t2.HALF_FLOAT : (s = e.get("OES_texture_half_float"), null !== s ? s.HALF_FLOAT_OES : null);
      if (1021 === n2) return t2.ALPHA;
      if (n2 === Bt) return t2.RGBA;
      if (1024 === n2) return t2.LUMINANCE;
      if (1025 === n2) return t2.LUMINANCE_ALPHA;
      if (n2 === Vt) return t2.DEPTH_COMPONENT;
      if (n2 === kt) return t2.DEPTH_STENCIL;
      if (n2 === Fn) return s = e.get("EXT_sRGB"), null !== s ? s.SRGB_ALPHA_EXT : null;
      if (1028 === n2) return t2.RED;
      if (n2 === Wt) return t2.RED_INTEGER;
      if (1030 === n2) return t2.RG;
      if (n2 === jt) return t2.RG_INTEGER;
      if (n2 === qt) return t2.RGBA_INTEGER;
      if (n2 === Yt || n2 === Zt || n2 === Jt || n2 === Kt) if (a === $e) {
        if (s = e.get("WEBGL_compressed_texture_s3tc_srgb"), null === s) return null;
        if (n2 === Yt) return s.COMPRESSED_SRGB_S3TC_DXT1_EXT;
        if (n2 === Zt) return s.COMPRESSED_SRGB_ALPHA_S3TC_DXT1_EXT;
        if (n2 === Jt) return s.COMPRESSED_SRGB_ALPHA_S3TC_DXT3_EXT;
        if (n2 === Kt) return s.COMPRESSED_SRGB_ALPHA_S3TC_DXT5_EXT;
      } else {
        if (s = e.get("WEBGL_compressed_texture_s3tc"), null === s) return null;
        if (n2 === Yt) return s.COMPRESSED_RGB_S3TC_DXT1_EXT;
        if (n2 === Zt) return s.COMPRESSED_RGBA_S3TC_DXT1_EXT;
        if (n2 === Jt) return s.COMPRESSED_RGBA_S3TC_DXT3_EXT;
        if (n2 === Kt) return s.COMPRESSED_RGBA_S3TC_DXT5_EXT;
      }
      if (n2 === $t || n2 === Qt || n2 === te || n2 === ee) {
        if (s = e.get("WEBGL_compressed_texture_pvrtc"), null === s) return null;
        if (n2 === $t) return s.COMPRESSED_RGB_PVRTC_4BPPV1_IMG;
        if (n2 === Qt) return s.COMPRESSED_RGB_PVRTC_2BPPV1_IMG;
        if (n2 === te) return s.COMPRESSED_RGBA_PVRTC_4BPPV1_IMG;
        if (n2 === ee) return s.COMPRESSED_RGBA_PVRTC_2BPPV1_IMG;
      }
      if (n2 === ne) return s = e.get("WEBGL_compressed_texture_etc1"), null !== s ? s.COMPRESSED_RGB_ETC1_WEBGL : null;
      if (n2 === ie || n2 === re) {
        if (s = e.get("WEBGL_compressed_texture_etc"), null === s) return null;
        if (n2 === ie) return a === $e ? s.COMPRESSED_SRGB8_ETC2 : s.COMPRESSED_RGB8_ETC2;
        if (n2 === re) return a === $e ? s.COMPRESSED_SRGB8_ALPHA8_ETC2_EAC : s.COMPRESSED_RGBA8_ETC2_EAC;
      }
      if (n2 === se || n2 === ae || n2 === oe || n2 === le || n2 === ce || n2 === he || n2 === ue || n2 === de || n2 === pe || n2 === me || n2 === fe || n2 === ge || n2 === _e || n2 === ve) {
        if (s = e.get("WEBGL_compressed_texture_astc"), null === s) return null;
        if (n2 === se) return a === $e ? s.COMPRESSED_SRGB8_ALPHA8_ASTC_4x4_KHR : s.COMPRESSED_RGBA_ASTC_4x4_KHR;
        if (n2 === ae) return a === $e ? s.COMPRESSED_SRGB8_ALPHA8_ASTC_5x4_KHR : s.COMPRESSED_RGBA_ASTC_5x4_KHR;
        if (n2 === oe) return a === $e ? s.COMPRESSED_SRGB8_ALPHA8_ASTC_5x5_KHR : s.COMPRESSED_RGBA_ASTC_5x5_KHR;
        if (n2 === le) return a === $e ? s.COMPRESSED_SRGB8_ALPHA8_ASTC_6x5_KHR : s.COMPRESSED_RGBA_ASTC_6x5_KHR;
        if (n2 === ce) return a === $e ? s.COMPRESSED_SRGB8_ALPHA8_ASTC_6x6_KHR : s.COMPRESSED_RGBA_ASTC_6x6_KHR;
        if (n2 === he) return a === $e ? s.COMPRESSED_SRGB8_ALPHA8_ASTC_8x5_KHR : s.COMPRESSED_RGBA_ASTC_8x5_KHR;
        if (n2 === ue) return a === $e ? s.COMPRESSED_SRGB8_ALPHA8_ASTC_8x6_KHR : s.COMPRESSED_RGBA_ASTC_8x6_KHR;
        if (n2 === de) return a === $e ? s.COMPRESSED_SRGB8_ALPHA8_ASTC_8x8_KHR : s.COMPRESSED_RGBA_ASTC_8x8_KHR;
        if (n2 === pe) return a === $e ? s.COMPRESSED_SRGB8_ALPHA8_ASTC_10x5_KHR : s.COMPRESSED_RGBA_ASTC_10x5_KHR;
        if (n2 === me) return a === $e ? s.COMPRESSED_SRGB8_ALPHA8_ASTC_10x6_KHR : s.COMPRESSED_RGBA_ASTC_10x6_KHR;
        if (n2 === fe) return a === $e ? s.COMPRESSED_SRGB8_ALPHA8_ASTC_10x8_KHR : s.COMPRESSED_RGBA_ASTC_10x8_KHR;
        if (n2 === ge) return a === $e ? s.COMPRESSED_SRGB8_ALPHA8_ASTC_10x10_KHR : s.COMPRESSED_RGBA_ASTC_10x10_KHR;
        if (n2 === _e) return a === $e ? s.COMPRESSED_SRGB8_ALPHA8_ASTC_12x10_KHR : s.COMPRESSED_RGBA_ASTC_12x10_KHR;
        if (n2 === ve) return a === $e ? s.COMPRESSED_SRGB8_ALPHA8_ASTC_12x12_KHR : s.COMPRESSED_RGBA_ASTC_12x12_KHR;
      }
      if (n2 === xe || n2 === ye || n2 === Me) {
        if (s = e.get("EXT_texture_compression_bptc"), null === s) return null;
        if (n2 === xe) return a === $e ? s.COMPRESSED_SRGB_ALPHA_BPTC_UNORM_EXT : s.COMPRESSED_RGBA_BPTC_UNORM_EXT;
        if (n2 === ye) return s.COMPRESSED_RGB_BPTC_SIGNED_FLOAT_EXT;
        if (n2 === Me) return s.COMPRESSED_RGB_BPTC_UNSIGNED_FLOAT_EXT;
      }
      if (36283 === n2 || n2 === be || n2 === Ee || n2 === Te) {
        if (s = e.get("EXT_texture_compression_rgtc"), null === s) return null;
        if (n2 === xe) return s.COMPRESSED_RED_RGTC1_EXT;
        if (n2 === be) return s.COMPRESSED_SIGNED_RED_RGTC1_EXT;
        if (n2 === Ee) return s.COMPRESSED_RED_GREEN_RGTC2_EXT;
        if (n2 === Te) return s.COMPRESSED_SIGNED_RED_GREEN_RGTC2_EXT;
      }
      return n2 === Ot ? i ? t2.UNSIGNED_INT_24_8 : (s = e.get("WEBGL_depth_texture"), null !== s ? s.UNSIGNED_INT_24_8_WEBGL : null) : void 0 !== t2[n2] ? t2[n2] : null;
    } };
  }
  var Gl = class extends ta {
    constructor(t2 = []) {
      super(), this.isArrayCamera = true, this.cameras = t2;
    }
  };
  var Wl = class extends Nr {
    constructor() {
      super(), this.isGroup = true, this.type = "Group";
    }
  };
  var Xl = { type: "move" };
  var jl = class {
    constructor() {
      this._targetRay = null, this._grip = null, this._hand = null;
    }
    getHandSpace() {
      return null === this._hand && (this._hand = new Wl(), this._hand.matrixAutoUpdate = false, this._hand.visible = false, this._hand.joints = {}, this._hand.inputState = { pinching: false }), this._hand;
    }
    getTargetRaySpace() {
      return null === this._targetRay && (this._targetRay = new Wl(), this._targetRay.matrixAutoUpdate = false, this._targetRay.visible = false, this._targetRay.hasLinearVelocity = false, this._targetRay.linearVelocity = new Ui(), this._targetRay.hasAngularVelocity = false, this._targetRay.angularVelocity = new Ui()), this._targetRay;
    }
    getGripSpace() {
      return null === this._grip && (this._grip = new Wl(), this._grip.matrixAutoUpdate = false, this._grip.visible = false, this._grip.hasLinearVelocity = false, this._grip.linearVelocity = new Ui(), this._grip.hasAngularVelocity = false, this._grip.angularVelocity = new Ui()), this._grip;
    }
    dispatchEvent(t2) {
      return null !== this._targetRay && this._targetRay.dispatchEvent(t2), null !== this._grip && this._grip.dispatchEvent(t2), null !== this._hand && this._hand.dispatchEvent(t2), this;
    }
    connect(t2) {
      if (t2 && t2.hand) {
        const e = this._hand;
        if (e) for (const n of t2.hand.values()) this._getHandJoint(e, n);
      }
      return this.dispatchEvent({ type: "connected", data: t2 }), this;
    }
    disconnect(t2) {
      return this.dispatchEvent({ type: "disconnected", data: t2 }), null !== this._targetRay && (this._targetRay.visible = false), null !== this._grip && (this._grip.visible = false), null !== this._hand && (this._hand.visible = false), this;
    }
    update(t2, e, n) {
      let i = null, r = null, s = null;
      const a = this._targetRay, o = this._grip, l2 = this._hand;
      if (t2 && "visible-blurred" !== e.session.visibilityState) {
        if (l2 && t2.hand) {
          s = true;
          for (const i3 of t2.hand.values()) {
            const t3 = e.getJointPose(i3, n), r3 = this._getHandJoint(l2, i3);
            null !== t3 && (r3.matrix.fromArray(t3.transform.matrix), r3.matrix.decompose(r3.position, r3.rotation, r3.scale), r3.matrixWorldNeedsUpdate = true, r3.jointRadius = t3.radius), r3.visible = null !== t3;
          }
          const i2 = l2.joints["index-finger-tip"], r2 = l2.joints["thumb-tip"], a2 = i2.position.distanceTo(r2.position), o2 = 0.02, c2 = 5e-3;
          l2.inputState.pinching && a2 > o2 + c2 ? (l2.inputState.pinching = false, this.dispatchEvent({ type: "pinchend", handedness: t2.handedness, target: this })) : !l2.inputState.pinching && a2 <= o2 - c2 && (l2.inputState.pinching = true, this.dispatchEvent({ type: "pinchstart", handedness: t2.handedness, target: this }));
        } else null !== o && t2.gripSpace && (r = e.getPose(t2.gripSpace, n), null !== r && (o.matrix.fromArray(r.transform.matrix), o.matrix.decompose(o.position, o.rotation, o.scale), o.matrixWorldNeedsUpdate = true, r.linearVelocity ? (o.hasLinearVelocity = true, o.linearVelocity.copy(r.linearVelocity)) : o.hasLinearVelocity = false, r.angularVelocity ? (o.hasAngularVelocity = true, o.angularVelocity.copy(r.angularVelocity)) : o.hasAngularVelocity = false));
        null !== a && (i = e.getPose(t2.targetRaySpace, n), null === i && null !== r && (i = r), null !== i && (a.matrix.fromArray(i.transform.matrix), a.matrix.decompose(a.position, a.rotation, a.scale), a.matrixWorldNeedsUpdate = true, i.linearVelocity ? (a.hasLinearVelocity = true, a.linearVelocity.copy(i.linearVelocity)) : a.hasLinearVelocity = false, i.angularVelocity ? (a.hasAngularVelocity = true, a.angularVelocity.copy(i.angularVelocity)) : a.hasAngularVelocity = false, this.dispatchEvent(Xl)));
      }
      return null !== a && (a.visible = null !== i), null !== o && (o.visible = null !== r), null !== l2 && (l2.visible = null !== s), this;
    }
    _getHandJoint(t2, e) {
      if (void 0 === t2.joints[e.jointName]) {
        const n = new Wl();
        n.matrixAutoUpdate = false, n.visible = false, t2.joints[e.jointName] = n, t2.add(n);
      }
      return t2.joints[e.jointName];
    }
  };
  var ql = class extends Hn {
    constructor(t2, e) {
      super();
      const n = this;
      let i = null, r = 1, s = null, a = "local-floor", o = 1, l2 = null, c2 = null, h2 = null, u2 = null, d2 = null, p2 = null;
      const m = e.getContextAttributes();
      let f = null, g = null;
      const _ = [], v = [], x = new ti();
      let y = null;
      const M2 = new ta();
      M2.layers.enable(1), M2.viewport = new Ei();
      const S = new ta();
      S.layers.enable(2), S.viewport = new Ei();
      const b = [M2, S], E = new Gl();
      E.layers.enable(1), E.layers.enable(2);
      let T = null, w = null;
      function A(t3) {
        const e2 = v.indexOf(t3.inputSource);
        if (-1 === e2) return;
        const n2 = _[e2];
        void 0 !== n2 && (n2.update(t3.inputSource, t3.frame, l2 || s), n2.dispatchEvent({ type: t3.type, data: t3.inputSource }));
      }
      function R() {
        i.removeEventListener("select", A), i.removeEventListener("selectstart", A), i.removeEventListener("selectend", A), i.removeEventListener("squeeze", A), i.removeEventListener("squeezestart", A), i.removeEventListener("squeezeend", A), i.removeEventListener("end", R), i.removeEventListener("inputsourceschange", C);
        for (let t3 = 0; t3 < _.length; t3++) {
          const e2 = v[t3];
          null !== e2 && (v[t3] = null, _[t3].disconnect(e2));
        }
        T = null, w = null, t2.setRenderTarget(f), d2 = null, u2 = null, h2 = null, i = null, g = null, N.stop(), n.isPresenting = false, t2.setPixelRatio(y), t2.setSize(x.width, x.height, false), n.dispatchEvent({ type: "sessionend" });
      }
      function C(t3) {
        for (let e2 = 0; e2 < t3.removed.length; e2++) {
          const n2 = t3.removed[e2], i2 = v.indexOf(n2);
          i2 >= 0 && (v[i2] = null, _[i2].disconnect(n2));
        }
        for (let e2 = 0; e2 < t3.added.length; e2++) {
          const n2 = t3.added[e2];
          let i2 = v.indexOf(n2);
          if (-1 === i2) {
            for (let t4 = 0; t4 < _.length; t4++) {
              if (t4 >= v.length) {
                v.push(n2), i2 = t4;
                break;
              }
              if (null === v[t4]) {
                v[t4] = n2, i2 = t4;
                break;
              }
            }
            if (-1 === i2) break;
          }
          const r2 = _[i2];
          r2 && r2.connect(n2);
        }
      }
      this.cameraAutoUpdate = true, this.enabled = false, this.isPresenting = false, this.getController = function(t3) {
        let e2 = _[t3];
        return void 0 === e2 && (e2 = new jl(), _[t3] = e2), e2.getTargetRaySpace();
      }, this.getControllerGrip = function(t3) {
        let e2 = _[t3];
        return void 0 === e2 && (e2 = new jl(), _[t3] = e2), e2.getGripSpace();
      }, this.getHand = function(t3) {
        let e2 = _[t3];
        return void 0 === e2 && (e2 = new jl(), _[t3] = e2), e2.getHandSpace();
      }, this.setFramebufferScaleFactor = function(t3) {
        r = t3, true === n.isPresenting && console.warn("THREE.WebXRManager: Cannot change framebuffer scale while presenting.");
      }, this.setReferenceSpaceType = function(t3) {
        a = t3, true === n.isPresenting && console.warn("THREE.WebXRManager: Cannot change reference space type while presenting.");
      }, this.getReferenceSpace = function() {
        return l2 || s;
      }, this.setReferenceSpace = function(t3) {
        l2 = t3;
      }, this.getBaseLayer = function() {
        return null !== u2 ? u2 : d2;
      }, this.getBinding = function() {
        return h2;
      }, this.getFrame = function() {
        return p2;
      }, this.getSession = function() {
        return i;
      }, this.setSession = async function(c3) {
        if (i = c3, null !== i) {
          if (f = t2.getRenderTarget(), i.addEventListener("select", A), i.addEventListener("selectstart", A), i.addEventListener("selectend", A), i.addEventListener("squeeze", A), i.addEventListener("squeezestart", A), i.addEventListener("squeezeend", A), i.addEventListener("end", R), i.addEventListener("inputsourceschange", C), true !== m.xrCompatible && await e.makeXRCompatible(), y = t2.getPixelRatio(), t2.getSize(x), void 0 === i.renderState.layers || false === t2.capabilities.isWebGL2) {
            const n2 = { antialias: void 0 !== i.renderState.layers || m.antialias, alpha: true, depth: m.depth, stencil: m.stencil, framebufferScaleFactor: r };
            d2 = new XRWebGLLayer(i, e, n2), i.updateRenderState({ baseLayer: d2 }), t2.setPixelRatio(1), t2.setSize(d2.framebufferWidth, d2.framebufferHeight, false), g = new wi(d2.framebufferWidth, d2.framebufferHeight, { format: Bt, type: wt, colorSpace: t2.outputColorSpace, stencilBuffer: m.stencil });
          } else {
            let n2 = null, s2 = null, a2 = null;
            m.depth && (a2 = m.stencil ? e.DEPTH24_STENCIL8 : e.DEPTH_COMPONENT24, n2 = m.stencil ? kt : Vt, s2 = m.stencil ? Ot : Lt);
            const o2 = { colorFormat: e.RGBA8, depthFormat: a2, scaleFactor: r };
            h2 = new XRWebGLBinding(i, e), u2 = h2.createProjectionLayer(o2), i.updateRenderState({ layers: [u2] }), t2.setPixelRatio(1), t2.setSize(u2.textureWidth, u2.textureHeight, false), g = new wi(u2.textureWidth, u2.textureHeight, { format: Bt, type: wt, depthTexture: new Ka(u2.textureWidth, u2.textureHeight, s2, void 0, void 0, void 0, void 0, void 0, void 0, n2), stencilBuffer: m.stencil, colorSpace: t2.outputColorSpace, samples: m.antialias ? 4 : 0 });
            t2.properties.get(g).__ignoreDepthValues = u2.ignoreDepthValues;
          }
          g.isXRRenderTarget = true, this.setFoveation(o), l2 = null, s = await i.requestReferenceSpace(a), N.setContext(i), N.start(), n.isPresenting = true, n.dispatchEvent({ type: "sessionstart" });
        }
      }, this.getEnvironmentBlendMode = function() {
        if (null !== i) return i.environmentBlendMode;
      };
      const P2 = new Ui(), L2 = new Ui();
      function I(t3, e2) {
        null === e2 ? t3.matrixWorld.copy(t3.matrix) : t3.matrixWorld.multiplyMatrices(e2.matrixWorld, t3.matrix), t3.matrixWorldInverse.copy(t3.matrixWorld).invert();
      }
      this.updateCamera = function(t3) {
        if (null === i) return;
        E.near = S.near = M2.near = t3.near, E.far = S.far = M2.far = t3.far, T === E.near && w === E.far || (i.updateRenderState({ depthNear: E.near, depthFar: E.far }), T = E.near, w = E.far);
        const e2 = t3.parent, n2 = E.cameras;
        I(E, e2);
        for (let t4 = 0; t4 < n2.length; t4++) I(n2[t4], e2);
        2 === n2.length ? function(t4, e3, n3) {
          P2.setFromMatrixPosition(e3.matrixWorld), L2.setFromMatrixPosition(n3.matrixWorld);
          const i2 = P2.distanceTo(L2), r2 = e3.projectionMatrix.elements, s2 = n3.projectionMatrix.elements, a2 = r2[14] / (r2[10] - 1), o2 = r2[14] / (r2[10] + 1), l3 = (r2[9] + 1) / r2[5], c3 = (r2[9] - 1) / r2[5], h3 = (r2[8] - 1) / r2[0], u3 = (s2[8] + 1) / s2[0], d3 = a2 * h3, p3 = a2 * u3, m2 = i2 / (-h3 + u3), f2 = m2 * -h3;
          e3.matrixWorld.decompose(t4.position, t4.quaternion, t4.scale), t4.translateX(f2), t4.translateZ(m2), t4.matrixWorld.compose(t4.position, t4.quaternion, t4.scale), t4.matrixWorldInverse.copy(t4.matrixWorld).invert();
          const g2 = a2 + m2, _2 = o2 + m2, v2 = d3 - f2, x2 = p3 + (i2 - f2), y2 = l3 * o2 / _2 * g2, M3 = c3 * o2 / _2 * g2;
          t4.projectionMatrix.makePerspective(v2, x2, y2, M3, g2, _2), t4.projectionMatrixInverse.copy(t4.projectionMatrix).invert();
        }(E, M2, S) : E.projectionMatrix.copy(M2.projectionMatrix), function(t4, e3, n3) {
          null === n3 ? t4.matrix.copy(e3.matrixWorld) : (t4.matrix.copy(n3.matrixWorld), t4.matrix.invert(), t4.matrix.multiply(e3.matrixWorld));
          t4.matrix.decompose(t4.position, t4.quaternion, t4.scale), t4.updateMatrixWorld(true), t4.projectionMatrix.copy(e3.projectionMatrix), t4.projectionMatrixInverse.copy(e3.projectionMatrixInverse), t4.isPerspectiveCamera && (t4.fov = 2 * Wn * Math.atan(1 / t4.projectionMatrix.elements[5]), t4.zoom = 1);
        }(t3, E, e2);
      }, this.getCamera = function() {
        return E;
      }, this.getFoveation = function() {
        if (null !== u2 || null !== d2) return o;
      }, this.setFoveation = function(t3) {
        o = t3, null !== u2 && (u2.fixedFoveation = t3), null !== d2 && void 0 !== d2.fixedFoveation && (d2.fixedFoveation = t3);
      };
      let U = null;
      const N = new da();
      N.setAnimationLoop(function(e2, i2) {
        if (c2 = i2.getViewerPose(l2 || s), p2 = i2, null !== c2) {
          const e3 = c2.views;
          null !== d2 && (t2.setRenderTargetFramebuffer(g, d2.framebuffer), t2.setRenderTarget(g));
          let n2 = false;
          e3.length !== E.cameras.length && (E.cameras.length = 0, n2 = true);
          for (let i3 = 0; i3 < e3.length; i3++) {
            const r2 = e3[i3];
            let s2 = null;
            if (null !== d2) s2 = d2.getViewport(r2);
            else {
              const e4 = h2.getViewSubImage(u2, r2);
              s2 = e4.viewport, 0 === i3 && (t2.setRenderTargetTextures(g, e4.colorTexture, u2.ignoreDepthValues ? void 0 : e4.depthStencilTexture), t2.setRenderTarget(g));
            }
            let a2 = b[i3];
            void 0 === a2 && (a2 = new ta(), a2.layers.enable(i3), a2.viewport = new Ei(), b[i3] = a2), a2.matrix.fromArray(r2.transform.matrix), a2.matrix.decompose(a2.position, a2.quaternion, a2.scale), a2.projectionMatrix.fromArray(r2.projectionMatrix), a2.projectionMatrixInverse.copy(a2.projectionMatrix).invert(), a2.viewport.set(s2.x, s2.y, s2.width, s2.height), 0 === i3 && (E.matrix.copy(a2.matrix), E.matrix.decompose(E.position, E.quaternion, E.scale)), true === n2 && E.cameras.push(a2);
          }
        }
        for (let t3 = 0; t3 < _.length; t3++) {
          const e3 = v[t3], n2 = _[t3];
          null !== e3 && void 0 !== n2 && n2.update(e3, i2, l2 || s);
        }
        U && U(e2, i2), i2.detectedPlanes && n.dispatchEvent({ type: "planesdetected", data: i2 }), p2 = null;
      }), this.setAnimationLoop = function(t3) {
        U = t3;
      }, this.dispose = function() {
      };
    }
  };
  function Yl(t2, e) {
    function n(t3, e2) {
      true === t3.matrixAutoUpdate && t3.updateMatrix(), e2.value.copy(t3.matrix);
    }
    function i(i2, r) {
      i2.opacity.value = r.opacity, r.color && i2.diffuse.value.copy(r.color), r.emissive && i2.emissive.value.copy(r.emissive).multiplyScalar(r.emissiveIntensity), r.map && (i2.map.value = r.map, n(r.map, i2.mapTransform)), r.alphaMap && (i2.alphaMap.value = r.alphaMap, n(r.alphaMap, i2.alphaMapTransform)), r.bumpMap && (i2.bumpMap.value = r.bumpMap, n(r.bumpMap, i2.bumpMapTransform), i2.bumpScale.value = r.bumpScale, r.side === d && (i2.bumpScale.value *= -1)), r.normalMap && (i2.normalMap.value = r.normalMap, n(r.normalMap, i2.normalMapTransform), i2.normalScale.value.copy(r.normalScale), r.side === d && i2.normalScale.value.negate()), r.displacementMap && (i2.displacementMap.value = r.displacementMap, n(r.displacementMap, i2.displacementMapTransform), i2.displacementScale.value = r.displacementScale, i2.displacementBias.value = r.displacementBias), r.emissiveMap && (i2.emissiveMap.value = r.emissiveMap, n(r.emissiveMap, i2.emissiveMapTransform)), r.specularMap && (i2.specularMap.value = r.specularMap, n(r.specularMap, i2.specularMapTransform)), r.alphaTest > 0 && (i2.alphaTest.value = r.alphaTest);
      const s = e.get(r).envMap;
      if (s && (i2.envMap.value = s, i2.flipEnvMap.value = s.isCubeTexture && false === s.isRenderTargetTexture ? -1 : 1, i2.reflectivity.value = r.reflectivity, i2.ior.value = r.ior, i2.refractionRatio.value = r.refractionRatio), r.lightMap) {
        i2.lightMap.value = r.lightMap;
        const e2 = true === t2._useLegacyLights ? Math.PI : 1;
        i2.lightMapIntensity.value = r.lightMapIntensity * e2, n(r.lightMap, i2.lightMapTransform);
      }
      r.aoMap && (i2.aoMap.value = r.aoMap, i2.aoMapIntensity.value = r.aoMapIntensity, n(r.aoMap, i2.aoMapTransform));
    }
    return { refreshFogUniforms: function(e2, n2) {
      n2.color.getRGB(e2.fogColor.value, Js(t2)), n2.isFog ? (e2.fogNear.value = n2.near, e2.fogFar.value = n2.far) : n2.isFogExp2 && (e2.fogDensity.value = n2.density);
    }, refreshMaterialUniforms: function(t3, r, s, a, o) {
      r.isMeshBasicMaterial || r.isMeshLambertMaterial ? i(t3, r) : r.isMeshToonMaterial ? (i(t3, r), function(t4, e2) {
        e2.gradientMap && (t4.gradientMap.value = e2.gradientMap);
      }(t3, r)) : r.isMeshPhongMaterial ? (i(t3, r), function(t4, e2) {
        t4.specular.value.copy(e2.specular), t4.shininess.value = Math.max(e2.shininess, 1e-4);
      }(t3, r)) : r.isMeshStandardMaterial ? (i(t3, r), function(t4, i2) {
        t4.metalness.value = i2.metalness, i2.metalnessMap && (t4.metalnessMap.value = i2.metalnessMap, n(i2.metalnessMap, t4.metalnessMapTransform));
        t4.roughness.value = i2.roughness, i2.roughnessMap && (t4.roughnessMap.value = i2.roughnessMap, n(i2.roughnessMap, t4.roughnessMapTransform));
        const r2 = e.get(i2).envMap;
        r2 && (t4.envMapIntensity.value = i2.envMapIntensity);
      }(t3, r), r.isMeshPhysicalMaterial && function(t4, e2, i2) {
        t4.ior.value = e2.ior, e2.sheen > 0 && (t4.sheenColor.value.copy(e2.sheenColor).multiplyScalar(e2.sheen), t4.sheenRoughness.value = e2.sheenRoughness, e2.sheenColorMap && (t4.sheenColorMap.value = e2.sheenColorMap, n(e2.sheenColorMap, t4.sheenColorMapTransform)), e2.sheenRoughnessMap && (t4.sheenRoughnessMap.value = e2.sheenRoughnessMap, n(e2.sheenRoughnessMap, t4.sheenRoughnessMapTransform)));
        e2.clearcoat > 0 && (t4.clearcoat.value = e2.clearcoat, t4.clearcoatRoughness.value = e2.clearcoatRoughness, e2.clearcoatMap && (t4.clearcoatMap.value = e2.clearcoatMap, n(e2.clearcoatMap, t4.clearcoatMapTransform)), e2.clearcoatRoughnessMap && (t4.clearcoatRoughnessMap.value = e2.clearcoatRoughnessMap, n(e2.clearcoatRoughnessMap, t4.clearcoatRoughnessMapTransform)), e2.clearcoatNormalMap && (t4.clearcoatNormalMap.value = e2.clearcoatNormalMap, n(e2.clearcoatNormalMap, t4.clearcoatNormalMapTransform), t4.clearcoatNormalScale.value.copy(e2.clearcoatNormalScale), e2.side === d && t4.clearcoatNormalScale.value.negate()));
        e2.iridescence > 0 && (t4.iridescence.value = e2.iridescence, t4.iridescenceIOR.value = e2.iridescenceIOR, t4.iridescenceThicknessMinimum.value = e2.iridescenceThicknessRange[0], t4.iridescenceThicknessMaximum.value = e2.iridescenceThicknessRange[1], e2.iridescenceMap && (t4.iridescenceMap.value = e2.iridescenceMap, n(e2.iridescenceMap, t4.iridescenceMapTransform)), e2.iridescenceThicknessMap && (t4.iridescenceThicknessMap.value = e2.iridescenceThicknessMap, n(e2.iridescenceThicknessMap, t4.iridescenceThicknessMapTransform)));
        e2.transmission > 0 && (t4.transmission.value = e2.transmission, t4.transmissionSamplerMap.value = i2.texture, t4.transmissionSamplerSize.value.set(i2.width, i2.height), e2.transmissionMap && (t4.transmissionMap.value = e2.transmissionMap, n(e2.transmissionMap, t4.transmissionMapTransform)), t4.thickness.value = e2.thickness, e2.thicknessMap && (t4.thicknessMap.value = e2.thicknessMap, n(e2.thicknessMap, t4.thicknessMapTransform)), t4.attenuationDistance.value = e2.attenuationDistance, t4.attenuationColor.value.copy(e2.attenuationColor));
        e2.anisotropy > 0 && (t4.anisotropyVector.value.set(e2.anisotropy * Math.cos(e2.anisotropyRotation), e2.anisotropy * Math.sin(e2.anisotropyRotation)), e2.anisotropyMap && (t4.anisotropyMap.value = e2.anisotropyMap, n(e2.anisotropyMap, t4.anisotropyMapTransform)));
        t4.specularIntensity.value = e2.specularIntensity, t4.specularColor.value.copy(e2.specularColor), e2.specularColorMap && (t4.specularColorMap.value = e2.specularColorMap, n(e2.specularColorMap, t4.specularColorMapTransform));
        e2.specularIntensityMap && (t4.specularIntensityMap.value = e2.specularIntensityMap, n(e2.specularIntensityMap, t4.specularIntensityMapTransform));
      }(t3, r, o)) : r.isMeshMatcapMaterial ? (i(t3, r), function(t4, e2) {
        e2.matcap && (t4.matcap.value = e2.matcap);
      }(t3, r)) : r.isMeshDepthMaterial ? i(t3, r) : r.isMeshDistanceMaterial ? (i(t3, r), function(t4, n2) {
        const i2 = e.get(n2).light;
        t4.referencePosition.value.setFromMatrixPosition(i2.matrixWorld), t4.nearDistance.value = i2.shadow.camera.near, t4.farDistance.value = i2.shadow.camera.far;
      }(t3, r)) : r.isMeshNormalMaterial ? i(t3, r) : r.isLineBasicMaterial ? (function(t4, e2) {
        t4.diffuse.value.copy(e2.color), t4.opacity.value = e2.opacity, e2.map && (t4.map.value = e2.map, n(e2.map, t4.mapTransform));
      }(t3, r), r.isLineDashedMaterial && function(t4, e2) {
        t4.dashSize.value = e2.dashSize, t4.totalSize.value = e2.dashSize + e2.gapSize, t4.scale.value = e2.scale;
      }(t3, r)) : r.isPointsMaterial ? function(t4, e2, i2, r2) {
        t4.diffuse.value.copy(e2.color), t4.opacity.value = e2.opacity, t4.size.value = e2.size * i2, t4.scale.value = 0.5 * r2, e2.map && (t4.map.value = e2.map, n(e2.map, t4.uvTransform));
        e2.alphaMap && (t4.alphaMap.value = e2.alphaMap, n(e2.alphaMap, t4.alphaMapTransform));
        e2.alphaTest > 0 && (t4.alphaTest.value = e2.alphaTest);
      }(t3, r, s, a) : r.isSpriteMaterial ? function(t4, e2) {
        t4.diffuse.value.copy(e2.color), t4.opacity.value = e2.opacity, t4.rotation.value = e2.rotation, e2.map && (t4.map.value = e2.map, n(e2.map, t4.mapTransform));
        e2.alphaMap && (t4.alphaMap.value = e2.alphaMap, n(e2.alphaMap, t4.alphaMapTransform));
        e2.alphaTest > 0 && (t4.alphaTest.value = e2.alphaTest);
      }(t3, r) : r.isShadowMaterial ? (t3.color.value.copy(r.color), t3.opacity.value = r.opacity) : r.isShaderMaterial && (r.uniformsNeedUpdate = false);
    } };
  }
  function Zl(t2, e, n, i) {
    let r = {}, s = {}, a = [];
    const o = n.isWebGL2 ? t2.getParameter(t2.MAX_UNIFORM_BUFFER_BINDINGS) : 0;
    function l2(t3, e2, n2, i2) {
      const r2 = t3.value, s2 = e2 + "_" + n2;
      if (void 0 === i2[s2]) return i2[s2] = "number" == typeof r2 || "boolean" == typeof r2 ? r2 : r2.clone(), true;
      {
        const t4 = i2[s2];
        if ("number" == typeof r2 || "boolean" == typeof r2) {
          if (t4 !== r2) return i2[s2] = r2, true;
        } else if (false === t4.equals(r2)) return t4.copy(r2), true;
      }
      return false;
    }
    function c2(t3) {
      const e2 = { boundary: 0, storage: 0 };
      return "number" == typeof t3 || "boolean" == typeof t3 ? (e2.boundary = 4, e2.storage = 4) : t3.isVector2 ? (e2.boundary = 8, e2.storage = 8) : t3.isVector3 || t3.isColor ? (e2.boundary = 16, e2.storage = 12) : t3.isVector4 ? (e2.boundary = 16, e2.storage = 16) : t3.isMatrix3 ? (e2.boundary = 48, e2.storage = 48) : t3.isMatrix4 ? (e2.boundary = 64, e2.storage = 64) : t3.isTexture ? console.warn("THREE.WebGLRenderer: Texture samplers can not be part of an uniforms group.") : console.warn("THREE.WebGLRenderer: Unsupported uniform value type.", t3), e2;
    }
    function h2(e2) {
      const n2 = e2.target;
      n2.removeEventListener("dispose", h2);
      const i2 = a.indexOf(n2.__bindingPointIndex);
      a.splice(i2, 1), t2.deleteBuffer(r[n2.id]), delete r[n2.id], delete s[n2.id];
    }
    return { bind: function(t3, e2) {
      const n2 = e2.program;
      i.uniformBlockBinding(t3, n2);
    }, update: function(n2, u2) {
      let d2 = r[n2.id];
      void 0 === d2 && (!function(t3) {
        const e2 = t3.uniforms;
        let n3 = 0;
        const i2 = 16;
        for (let t4 = 0, r3 = e2.length; t4 < r3; t4++) {
          const r4 = Array.isArray(e2[t4]) ? e2[t4] : [e2[t4]];
          for (let t5 = 0, e3 = r4.length; t5 < e3; t5++) {
            const e4 = r4[t5], s2 = Array.isArray(e4.value) ? e4.value : [e4.value];
            for (let t6 = 0, r5 = s2.length; t6 < r5; t6++) {
              const r6 = c2(s2[t6]), a2 = n3 % i2;
              0 !== a2 && i2 - a2 < r6.boundary && (n3 += i2 - a2), e4.__data = new Float32Array(r6.storage / Float32Array.BYTES_PER_ELEMENT), e4.__offset = n3, n3 += r6.storage;
            }
          }
        }
        const r2 = n3 % i2;
        r2 > 0 && (n3 += i2 - r2);
        t3.__size = n3, t3.__cache = {};
      }(n2), d2 = function(e2) {
        const n3 = function() {
          for (let t3 = 0; t3 < o; t3++) if (-1 === a.indexOf(t3)) return a.push(t3), t3;
          return console.error("THREE.WebGLRenderer: Maximum number of simultaneously usable uniforms groups reached."), 0;
        }();
        e2.__bindingPointIndex = n3;
        const i2 = t2.createBuffer(), r2 = e2.__size, s2 = e2.usage;
        return t2.bindBuffer(t2.UNIFORM_BUFFER, i2), t2.bufferData(t2.UNIFORM_BUFFER, r2, s2), t2.bindBuffer(t2.UNIFORM_BUFFER, null), t2.bindBufferBase(t2.UNIFORM_BUFFER, n3, i2), i2;
      }(n2), r[n2.id] = d2, n2.addEventListener("dispose", h2));
      const p2 = u2.program;
      i.updateUBOMapping(n2, p2);
      const m = e.render.frame;
      s[n2.id] !== m && (!function(e2) {
        const n3 = r[e2.id], i2 = e2.uniforms, s2 = e2.__cache;
        t2.bindBuffer(t2.UNIFORM_BUFFER, n3);
        for (let e3 = 0, n4 = i2.length; e3 < n4; e3++) {
          const n5 = Array.isArray(i2[e3]) ? i2[e3] : [i2[e3]];
          for (let i3 = 0, r2 = n5.length; i3 < r2; i3++) {
            const r3 = n5[i3];
            if (true === l2(r3, e3, i3, s2)) {
              const e4 = r3.__offset, n6 = Array.isArray(r3.value) ? r3.value : [r3.value];
              let i4 = 0;
              for (let s3 = 0; s3 < n6.length; s3++) {
                const a2 = n6[s3], o2 = c2(a2);
                "number" == typeof a2 || "boolean" == typeof a2 ? (r3.__data[0] = a2, t2.bufferSubData(t2.UNIFORM_BUFFER, e4 + i4, r3.__data)) : a2.isMatrix3 ? (r3.__data[0] = a2.elements[0], r3.__data[1] = a2.elements[1], r3.__data[2] = a2.elements[2], r3.__data[3] = 0, r3.__data[4] = a2.elements[3], r3.__data[5] = a2.elements[4], r3.__data[6] = a2.elements[5], r3.__data[7] = 0, r3.__data[8] = a2.elements[6], r3.__data[9] = a2.elements[7], r3.__data[10] = a2.elements[8], r3.__data[11] = 0) : (a2.toArray(r3.__data, i4), i4 += o2.storage / Float32Array.BYTES_PER_ELEMENT);
              }
              t2.bufferSubData(t2.UNIFORM_BUFFER, e4, r3.__data);
            }
          }
        }
        t2.bindBuffer(t2.UNIFORM_BUFFER, null);
      }(n2), s[n2.id] = m);
    }, dispose: function() {
      for (const e2 in r) t2.deleteBuffer(r[e2]);
      a = [], r = {}, s = {};
    } };
  }
  var Jl = class {
    constructor(e = {}) {
      const { canvas: n = oi(), context: i = null, depth: r = true, stencil: s = true, alpha: a = false, antialias: o = false, premultipliedAlpha: l2 = true, preserveDrawingBuffer: c2 = false, powerPreference: h2 = "default", failIfMajorPerformanceCaveat: p2 = false } = e;
      let m;
      this.isWebGLRenderer = true, m = null !== i ? i.getContextAttributes().alpha : a;
      const f = new Uint32Array(4), g = new Int32Array(4);
      let _ = null, v = null;
      const x = [], y = [];
      this.domElement = n, this.debug = { checkShaderErrors: true, onShaderError: null }, this.autoClear = true, this.autoClearColor = true, this.autoClearDepth = true, this.autoClearStencil = true, this.sortObjects = true, this.clippingPlanes = [], this.localClippingEnabled = false, this._outputColorSpace = qe, this._useLegacyLights = false, this.toneMapping = $, this.toneMappingExposure = 1;
      const M2 = this;
      let S = false, b = 0, E = 0, T = null, w = -1, A = null;
      const R = new Ei(), C = new Ei();
      let P2 = null;
      const L2 = new Kr(0);
      let I = 0, U = n.width, N = n.height, D = 1, O = null, F = null;
      const B = new Ei(0, 0, U, N), z = new Ei(0, 0, U, N);
      let H = false;
      const V = new ua();
      let k = false, G = false, W = null;
      const X = new cr(), j = new ti(), q = new Ui(), Y = { background: null, fog: null, environment: null, overrideMaterial: null, isScene: true };
      function Z2() {
        return null === T ? D : 1;
      }
      let J2, K2, Q2, tt2, et2, nt2, it2, rt2, st, at, ot2, lt2, ct2, ht2, ut2, dt2, pt2, mt2, ft2, gt2, _t2, vt, xt2, yt, Mt2 = i;
      function St2(t2, e2) {
        for (let i2 = 0; i2 < t2.length; i2++) {
          const r2 = t2[i2], s2 = n.getContext(r2, e2);
          if (null !== s2) return s2;
        }
        return null;
      }
      try {
        const e2 = { alpha: true, depth: r, stencil: s, antialias: o, premultipliedAlpha: l2, preserveDrawingBuffer: c2, powerPreference: h2, failIfMajorPerformanceCaveat: p2 };
        if ("setAttribute" in n && n.setAttribute("data-engine", `three.js r${t}`), n.addEventListener("webglcontextlost", At, false), n.addEventListener("webglcontextrestored", Rt, false), n.addEventListener("webglcontextcreationerror", Pt2, false), null === Mt2) {
          const t2 = ["webgl2", "webgl", "experimental-webgl"];
          if (true === M2.isWebGL1Renderer && t2.shift(), Mt2 = St2(t2, e2), null === Mt2) throw St2(t2) ? new Error("Error creating WebGL context with your selected attributes.") : new Error("Error creating WebGL context.");
        }
        "undefined" != typeof WebGLRenderingContext && Mt2 instanceof WebGLRenderingContext && console.warn("THREE.WebGLRenderer: WebGL 1 support was deprecated in r153 and will be removed in r163."), void 0 === Mt2.getShaderPrecisionFormat && (Mt2.getShaderPrecisionFormat = function() {
          return { rangeMin: 1, rangeMax: 1, precision: 1 };
        });
      } catch (t2) {
        throw console.error("THREE.WebGLRenderer: " + t2.message), t2;
      }
      function bt() {
        J2 = new Ga(Mt2), K2 = new Sa(Mt2, J2, e), J2.init(K2), vt = new kl(Mt2, J2, K2), Q2 = new Hl(Mt2, J2, K2), tt2 = new ja(Mt2), et2 = new wl(), nt2 = new Vl(Mt2, J2, Q2, et2, K2, vt, tt2), it2 = new Ea(M2), rt2 = new ka(M2), st = new pa(Mt2, K2), xt2 = new ya(Mt2, J2, st, K2), at = new Wa(Mt2, st, tt2, xt2), ot2 = new Ja(Mt2, at, st, tt2), ft2 = new Za(Mt2, K2, nt2), dt2 = new ba(et2), lt2 = new Tl(M2, it2, rt2, J2, K2, xt2, dt2), ct2 = new Yl(M2, et2), ht2 = new Pl(), ut2 = new Ol(J2, K2), mt2 = new xa(M2, it2, rt2, Q2, ot2, m, l2), pt2 = new zl(M2, ot2, K2), yt = new Zl(Mt2, tt2, K2, Q2), gt2 = new Ma(Mt2, J2, tt2, K2), _t2 = new Xa(Mt2, J2, tt2, K2), tt2.programs = lt2.programs, M2.capabilities = K2, M2.extensions = J2, M2.properties = et2, M2.renderLists = ht2, M2.shadowMap = pt2, M2.state = Q2, M2.info = tt2;
      }
      bt();
      const Tt = new ql(M2, Mt2);
      function At(t2) {
        t2.preventDefault(), console.log("THREE.WebGLRenderer: Context Lost."), S = true;
      }
      function Rt() {
        console.log("THREE.WebGLRenderer: Context Restored."), S = false;
        const t2 = tt2.autoReset, e2 = pt2.enabled, n2 = pt2.autoUpdate, i2 = pt2.needsUpdate, r2 = pt2.type;
        bt(), tt2.autoReset = t2, pt2.enabled = e2, pt2.autoUpdate = n2, pt2.needsUpdate = i2, pt2.type = r2;
      }
      function Pt2(t2) {
        console.error("THREE.WebGLRenderer: A WebGL context could not be created. Reason: ", t2.statusMessage);
      }
      function Ft(t2) {
        const e2 = t2.target;
        e2.removeEventListener("dispose", Ft), function(t3) {
          (function(t4) {
            const e3 = et2.get(t4).programs;
            void 0 !== e3 && (e3.forEach(function(t5) {
              lt2.releaseProgram(t5);
            }), t4.isShaderMaterial && lt2.releaseShaderCache(t4));
          })(t3), et2.remove(t3);
        }(e2);
      }
      function zt(t2, e2, n2) {
        true === t2.transparent && 2 === t2.side && false === t2.forceSinglePass ? (t2.side = d, t2.needsUpdate = true, Kt2(t2, e2, n2), t2.side = u, t2.needsUpdate = true, Kt2(t2, e2, n2), t2.side = 2) : Kt2(t2, e2, n2);
      }
      this.xr = Tt, this.getContext = function() {
        return Mt2;
      }, this.getContextAttributes = function() {
        return Mt2.getContextAttributes();
      }, this.forceContextLoss = function() {
        const t2 = J2.get("WEBGL_lose_context");
        t2 && t2.loseContext();
      }, this.forceContextRestore = function() {
        const t2 = J2.get("WEBGL_lose_context");
        t2 && t2.restoreContext();
      }, this.getPixelRatio = function() {
        return D;
      }, this.setPixelRatio = function(t2) {
        void 0 !== t2 && (D = t2, this.setSize(U, N, false));
      }, this.getSize = function(t2) {
        return t2.set(U, N);
      }, this.setSize = function(t2, e2, i2 = true) {
        Tt.isPresenting ? console.warn("THREE.WebGLRenderer: Can't change size while VR device is presenting.") : (U = t2, N = e2, n.width = Math.floor(t2 * D), n.height = Math.floor(e2 * D), true === i2 && (n.style.width = t2 + "px", n.style.height = e2 + "px"), this.setViewport(0, 0, t2, e2));
      }, this.getDrawingBufferSize = function(t2) {
        return t2.set(U * D, N * D).floor();
      }, this.setDrawingBufferSize = function(t2, e2, i2) {
        U = t2, N = e2, D = i2, n.width = Math.floor(t2 * i2), n.height = Math.floor(e2 * i2), this.setViewport(0, 0, t2, e2);
      }, this.getCurrentViewport = function(t2) {
        return t2.copy(R);
      }, this.getViewport = function(t2) {
        return t2.copy(B);
      }, this.setViewport = function(t2, e2, n2, i2) {
        t2.isVector4 ? B.set(t2.x, t2.y, t2.z, t2.w) : B.set(t2, e2, n2, i2), Q2.viewport(R.copy(B).multiplyScalar(D).floor());
      }, this.getScissor = function(t2) {
        return t2.copy(z);
      }, this.setScissor = function(t2, e2, n2, i2) {
        t2.isVector4 ? z.set(t2.x, t2.y, t2.z, t2.w) : z.set(t2, e2, n2, i2), Q2.scissor(C.copy(z).multiplyScalar(D).floor());
      }, this.getScissorTest = function() {
        return H;
      }, this.setScissorTest = function(t2) {
        Q2.setScissorTest(H = t2);
      }, this.setOpaqueSort = function(t2) {
        O = t2;
      }, this.setTransparentSort = function(t2) {
        F = t2;
      }, this.getClearColor = function(t2) {
        return t2.copy(mt2.getClearColor());
      }, this.setClearColor = function() {
        mt2.setClearColor.apply(mt2, arguments);
      }, this.getClearAlpha = function() {
        return mt2.getClearAlpha();
      }, this.setClearAlpha = function() {
        mt2.setClearAlpha.apply(mt2, arguments);
      }, this.clear = function(t2 = true, e2 = true, n2 = true) {
        let i2 = 0;
        if (t2) {
          let t3 = false;
          if (null !== T) {
            const e3 = T.texture.format;
            t3 = e3 === qt || e3 === jt || e3 === Wt;
          }
          if (t3) {
            const t4 = T.texture.type, e3 = t4 === wt || t4 === Lt || t4 === Ct || t4 === Ot || t4 === Nt || t4 === Dt, n3 = mt2.getClearColor(), i3 = mt2.getClearAlpha(), r2 = n3.r, s2 = n3.g, a2 = n3.b;
            e3 ? (f[0] = r2, f[1] = s2, f[2] = a2, f[3] = i3, Mt2.clearBufferuiv(Mt2.COLOR, 0, f)) : (g[0] = r2, g[1] = s2, g[2] = a2, g[3] = i3, Mt2.clearBufferiv(Mt2.COLOR, 0, g));
          } else i2 |= Mt2.COLOR_BUFFER_BIT;
        }
        e2 && (i2 |= Mt2.DEPTH_BUFFER_BIT), n2 && (i2 |= Mt2.STENCIL_BUFFER_BIT, this.state.buffers.stencil.setMask(4294967295)), Mt2.clear(i2);
      }, this.clearColor = function() {
        this.clear(true, false, false);
      }, this.clearDepth = function() {
        this.clear(false, true, false);
      }, this.clearStencil = function() {
        this.clear(false, false, true);
      }, this.dispose = function() {
        n.removeEventListener("webglcontextlost", At, false), n.removeEventListener("webglcontextrestored", Rt, false), n.removeEventListener("webglcontextcreationerror", Pt2, false), ht2.dispose(), ut2.dispose(), et2.dispose(), it2.dispose(), rt2.dispose(), ot2.dispose(), xt2.dispose(), yt.dispose(), lt2.dispose(), Tt.dispose(), Tt.removeEventListener("sessionstart", Vt2), Tt.removeEventListener("sessionend", kt2), W && (W.dispose(), W = null), Gt.stop();
      }, this.renderBufferDirect = function(t2, e2, n2, i2, r2, s2) {
        null === e2 && (e2 = Y);
        const a2 = r2.isMesh && r2.matrixWorld.determinant() < 0, o2 = function(t3, e3, n3, i3, r3) {
          true !== e3.isScene && (e3 = Y);
          nt2.resetTextureUnits();
          const s3 = e3.fog, a3 = i3.isMeshStandardMaterial ? e3.environment : null, o3 = null === T ? M2.outputColorSpace : true === T.isXRRenderTarget ? T.texture.colorSpace : Ye, l4 = (i3.isMeshStandardMaterial ? rt2 : it2).get(i3.envMap || a3), c4 = true === i3.vertexColors && !!n3.attributes.color && 4 === n3.attributes.color.itemSize, h4 = !!n3.attributes.tangent && (!!i3.normalMap || i3.anisotropy > 0), u3 = !!n3.morphAttributes.position, d3 = !!n3.morphAttributes.normal, p4 = !!n3.morphAttributes.color;
          let m3 = $;
          i3.toneMapped && (null !== T && true !== T.isXRRenderTarget || (m3 = M2.toneMapping));
          const f3 = n3.morphAttributes.position || n3.morphAttributes.normal || n3.morphAttributes.color, g3 = void 0 !== f3 ? f3.length : 0, _2 = et2.get(i3), x2 = v.state.lights;
          if (true === k && (true === G || t3 !== A)) {
            const e4 = t3 === A && i3.id === w;
            dt2.setState(i3, t3, e4);
          }
          let y2 = false;
          i3.version === _2.__version ? _2.needsLights && _2.lightsStateVersion !== x2.state.version || _2.outputColorSpace !== o3 || r3.isBatchedMesh && false === _2.batching ? y2 = true : r3.isBatchedMesh || true !== _2.batching ? r3.isInstancedMesh && false === _2.instancing ? y2 = true : r3.isInstancedMesh || true !== _2.instancing ? r3.isSkinnedMesh && false === _2.skinning ? y2 = true : r3.isSkinnedMesh || true !== _2.skinning ? r3.isInstancedMesh && true === _2.instancingColor && null === r3.instanceColor || r3.isInstancedMesh && false === _2.instancingColor && null !== r3.instanceColor || _2.envMap !== l4 || true === i3.fog && _2.fog !== s3 ? y2 = true : void 0 === _2.numClippingPlanes || _2.numClippingPlanes === dt2.numPlanes && _2.numIntersection === dt2.numIntersection ? (_2.vertexAlphas !== c4 || _2.vertexTangents !== h4 || _2.morphTargets !== u3 || _2.morphNormals !== d3 || _2.morphColors !== p4 || _2.toneMapping !== m3 || true === K2.isWebGL2 && _2.morphTargetsCount !== g3) && (y2 = true) : y2 = true : y2 = true : y2 = true : y2 = true : (y2 = true, _2.__version = i3.version);
          let S2 = _2.currentProgram;
          true === y2 && (S2 = Kt2(i3, e3, r3));
          let b2 = false, E2 = false, R2 = false;
          const C2 = S2.getUniforms(), P3 = _2.uniforms;
          Q2.useProgram(S2.program) && (b2 = true, E2 = true, R2 = true);
          i3.id !== w && (w = i3.id, E2 = true);
          if (b2 || A !== t3) {
            C2.setValue(Mt2, "projectionMatrix", t3.projectionMatrix), C2.setValue(Mt2, "viewMatrix", t3.matrixWorldInverse);
            const e4 = C2.map.cameraPosition;
            void 0 !== e4 && e4.setValue(Mt2, q.setFromMatrixPosition(t3.matrixWorld)), K2.logarithmicDepthBuffer && C2.setValue(Mt2, "logDepthBufFC", 2 / (Math.log(t3.far + 1) / Math.LN2)), (i3.isMeshPhongMaterial || i3.isMeshToonMaterial || i3.isMeshLambertMaterial || i3.isMeshBasicMaterial || i3.isMeshStandardMaterial || i3.isShaderMaterial) && C2.setValue(Mt2, "isOrthographic", true === t3.isOrthographicCamera), A !== t3 && (A = t3, E2 = true, R2 = true);
          }
          if (r3.isSkinnedMesh) {
            C2.setOptional(Mt2, r3, "bindMatrix"), C2.setOptional(Mt2, r3, "bindMatrixInverse");
            const t4 = r3.skeleton;
            t4 && (K2.floatVertexTextures ? (null === t4.boneTexture && t4.computeBoneTexture(), C2.setValue(Mt2, "boneTexture", t4.boneTexture, nt2)) : console.warn("THREE.WebGLRenderer: SkinnedMesh can only be used with WebGL 2. With WebGL 1 OES_texture_float and vertex textures support is required."));
          }
          r3.isBatchedMesh && (C2.setOptional(Mt2, r3, "batchingTexture"), C2.setValue(Mt2, "batchingTexture", r3._matricesTexture, nt2));
          const L3 = n3.morphAttributes;
          (void 0 !== L3.position || void 0 !== L3.normal || void 0 !== L3.color && true === K2.isWebGL2) && ft2.update(r3, n3, S2);
          (E2 || _2.receiveShadow !== r3.receiveShadow) && (_2.receiveShadow = r3.receiveShadow, C2.setValue(Mt2, "receiveShadow", r3.receiveShadow));
          i3.isMeshGouraudMaterial && null !== i3.envMap && (P3.envMap.value = l4, P3.flipEnvMap.value = l4.isCubeTexture && false === l4.isRenderTargetTexture ? -1 : 1);
          E2 && (C2.setValue(Mt2, "toneMappingExposure", M2.toneMappingExposure), _2.needsLights && (U2 = R2, (I2 = P3).ambientLightColor.needsUpdate = U2, I2.lightProbe.needsUpdate = U2, I2.directionalLights.needsUpdate = U2, I2.directionalLightShadows.needsUpdate = U2, I2.pointLights.needsUpdate = U2, I2.pointLightShadows.needsUpdate = U2, I2.spotLights.needsUpdate = U2, I2.spotLightShadows.needsUpdate = U2, I2.rectAreaLights.needsUpdate = U2, I2.hemisphereLights.needsUpdate = U2), s3 && true === i3.fog && ct2.refreshFogUniforms(P3, s3), ct2.refreshMaterialUniforms(P3, i3, D, N, W), il.upload(Mt2, $t2(_2), P3, nt2));
          var I2, U2;
          i3.isShaderMaterial && true === i3.uniformsNeedUpdate && (il.upload(Mt2, $t2(_2), P3, nt2), i3.uniformsNeedUpdate = false);
          i3.isSpriteMaterial && C2.setValue(Mt2, "center", r3.center);
          if (C2.setValue(Mt2, "modelViewMatrix", r3.modelViewMatrix), C2.setValue(Mt2, "normalMatrix", r3.normalMatrix), C2.setValue(Mt2, "modelMatrix", r3.matrixWorld), i3.isShaderMaterial || i3.isRawShaderMaterial) {
            const t4 = i3.uniformsGroups;
            for (let e4 = 0, n4 = t4.length; e4 < n4; e4++) if (K2.isWebGL2) {
              const n5 = t4[e4];
              yt.update(n5, S2), yt.bind(n5, S2);
            } else console.warn("THREE.WebGLRenderer: Uniform Buffer Objects can only be used with WebGL 2.");
          }
          return S2;
        }(t2, e2, n2, i2, r2);
        Q2.setMaterial(i2, a2);
        let l3 = n2.index, c3 = 1;
        if (true === i2.wireframe) {
          if (l3 = at.getWireframeAttribute(n2), void 0 === l3) return;
          c3 = 2;
        }
        const h3 = n2.drawRange, u2 = n2.attributes.position;
        let d2 = h3.start * c3, p3 = (h3.start + h3.count) * c3;
        null !== s2 && (d2 = Math.max(d2, s2.start * c3), p3 = Math.min(p3, (s2.start + s2.count) * c3)), null !== l3 ? (d2 = Math.max(d2, 0), p3 = Math.min(p3, l3.count)) : null != u2 && (d2 = Math.max(d2, 0), p3 = Math.min(p3, u2.count));
        const m2 = p3 - d2;
        if (m2 < 0 || m2 === 1 / 0) return;
        let f2;
        xt2.setup(r2, i2, o2, n2, l3);
        let g2 = gt2;
        if (null !== l3 && (f2 = st.get(l3), g2 = _t2, g2.setIndex(f2)), r2.isMesh) true === i2.wireframe ? (Q2.setLineWidth(i2.wireframeLinewidth * Z2()), g2.setMode(Mt2.LINES)) : g2.setMode(Mt2.TRIANGLES);
        else if (r2.isLine) {
          let t3 = i2.linewidth;
          void 0 === t3 && (t3 = 1), Q2.setLineWidth(t3 * Z2()), r2.isLineSegments ? g2.setMode(Mt2.LINES) : r2.isLineLoop ? g2.setMode(Mt2.LINE_LOOP) : g2.setMode(Mt2.LINE_STRIP);
        } else r2.isPoints ? g2.setMode(Mt2.POINTS) : r2.isSprite && g2.setMode(Mt2.TRIANGLES);
        if (r2.isBatchedMesh) g2.renderMultiDraw(r2._multiDrawStarts, r2._multiDrawCounts, r2._multiDrawCount);
        else if (r2.isInstancedMesh) g2.renderInstances(d2, m2, r2.count);
        else if (n2.isInstancedBufferGeometry) {
          const t3 = void 0 !== n2._maxInstanceCount ? n2._maxInstanceCount : 1 / 0, e3 = Math.min(n2.instanceCount, t3);
          g2.renderInstances(d2, m2, e3);
        } else g2.render(d2, m2);
      }, this.compile = function(t2, e2, n2 = null) {
        null === n2 && (n2 = t2), v = ut2.get(n2), v.init(), y.push(v), n2.traverseVisible(function(t3) {
          t3.isLight && t3.layers.test(e2.layers) && (v.pushLight(t3), t3.castShadow && v.pushShadow(t3));
        }), t2 !== n2 && t2.traverseVisible(function(t3) {
          t3.isLight && t3.layers.test(e2.layers) && (v.pushLight(t3), t3.castShadow && v.pushShadow(t3));
        }), v.setupLights(M2._useLegacyLights);
        const i2 = /* @__PURE__ */ new Set();
        return t2.traverse(function(t3) {
          const e3 = t3.material;
          if (e3) if (Array.isArray(e3)) for (let r2 = 0; r2 < e3.length; r2++) {
            const s2 = e3[r2];
            zt(s2, n2, t3), i2.add(s2);
          }
          else zt(e3, n2, t3), i2.add(e3);
        }), y.pop(), v = null, i2;
      }, this.compileAsync = function(t2, e2, n2 = null) {
        const i2 = this.compile(t2, e2, n2);
        return new Promise((e3) => {
          function n3() {
            i2.forEach(function(t3) {
              et2.get(t3).currentProgram.isReady() && i2.delete(t3);
            }), 0 !== i2.size ? setTimeout(n3, 10) : e3(t2);
          }
          null !== J2.get("KHR_parallel_shader_compile") ? n3() : setTimeout(n3, 10);
        });
      };
      let Ht = null;
      function Vt2() {
        Gt.stop();
      }
      function kt2() {
        Gt.start();
      }
      const Gt = new da();
      function Xt(t2, e2, n2, i2) {
        if (false === t2.visible) return;
        if (t2.layers.test(e2.layers)) {
          if (t2.isGroup) n2 = t2.renderOrder;
          else if (t2.isLOD) true === t2.autoUpdate && t2.update(e2);
          else if (t2.isLight) v.pushLight(t2), t2.castShadow && v.pushShadow(t2);
          else if (t2.isSprite) {
            if (!t2.frustumCulled || V.intersectsSprite(t2)) {
              i2 && q.setFromMatrixPosition(t2.matrixWorld).applyMatrix4(X);
              const e3 = ot2.update(t2), r3 = t2.material;
              r3.visible && _.push(t2, e3, r3, n2, q.z, null);
            }
          } else if ((t2.isMesh || t2.isLine || t2.isPoints) && (!t2.frustumCulled || V.intersectsObject(t2))) {
            const e3 = ot2.update(t2), r3 = t2.material;
            if (i2 && (void 0 !== t2.boundingSphere ? (null === t2.boundingSphere && t2.computeBoundingSphere(), q.copy(t2.boundingSphere.center)) : (null === e3.boundingSphere && e3.computeBoundingSphere(), q.copy(e3.boundingSphere.center)), q.applyMatrix4(t2.matrixWorld).applyMatrix4(X)), Array.isArray(r3)) {
              const i3 = e3.groups;
              for (let s2 = 0, a2 = i3.length; s2 < a2; s2++) {
                const a3 = i3[s2], o2 = r3[a3.materialIndex];
                o2 && o2.visible && _.push(t2, e3, o2, n2, q.z, a3);
              }
            } else r3.visible && _.push(t2, e3, r3, n2, q.z, null);
          }
        }
        const r2 = t2.children;
        for (let t3 = 0, s2 = r2.length; t3 < s2; t3++) Xt(r2[t3], e2, n2, i2);
      }
      function Yt2(t2, e2, n2, i2) {
        const r2 = t2.opaque, s2 = t2.transmissive, a2 = t2.transparent;
        v.setupLightsView(n2), true === k && dt2.setGlobalState(M2.clippingPlanes, n2), s2.length > 0 && function(t3, e3, n3, i3) {
          const r3 = true === n3.isScene ? n3.overrideMaterial : null;
          if (null !== r3) return;
          const s3 = K2.isWebGL2;
          null === W && (W = new wi(1, 1, { generateMipmaps: true, type: J2.has("EXT_color_buffer_half_float") ? Ut : wt, minFilter: Et, samples: s3 ? 4 : 0 }));
          M2.getDrawingBufferSize(j), s3 ? W.setSize(j.x, j.y) : W.setSize(Jn(j.x), Jn(j.y));
          const a3 = M2.getRenderTarget();
          M2.setRenderTarget(W), M2.getClearColor(L2), I = M2.getClearAlpha(), I < 1 && M2.setClearColor(16777215, 0.5);
          M2.clear();
          const o2 = M2.toneMapping;
          M2.toneMapping = $, Zt2(t3, n3, i3), nt2.updateMultisampleRenderTarget(W), nt2.updateRenderTargetMipmap(W);
          let l3 = false;
          for (let t4 = 0, r4 = e3.length; t4 < r4; t4++) {
            const r5 = e3[t4], s4 = r5.object, a4 = r5.geometry, o3 = r5.material, c3 = r5.group;
            if (2 === o3.side && s4.layers.test(i3.layers)) {
              const t5 = o3.side;
              o3.side = d, o3.needsUpdate = true, Jt2(s4, n3, i3, a4, o3, c3), o3.side = t5, o3.needsUpdate = true, l3 = true;
            }
          }
          true === l3 && (nt2.updateMultisampleRenderTarget(W), nt2.updateRenderTargetMipmap(W));
          M2.setRenderTarget(a3), M2.setClearColor(L2, I), M2.toneMapping = o2;
        }(r2, s2, e2, n2), i2 && Q2.viewport(R.copy(i2)), r2.length > 0 && Zt2(r2, e2, n2), s2.length > 0 && Zt2(s2, e2, n2), a2.length > 0 && Zt2(a2, e2, n2), Q2.buffers.depth.setTest(true), Q2.buffers.depth.setMask(true), Q2.buffers.color.setMask(true), Q2.setPolygonOffset(false);
      }
      function Zt2(t2, e2, n2) {
        const i2 = true === e2.isScene ? e2.overrideMaterial : null;
        for (let r2 = 0, s2 = t2.length; r2 < s2; r2++) {
          const s3 = t2[r2], a2 = s3.object, o2 = s3.geometry, l3 = null === i2 ? s3.material : i2, c3 = s3.group;
          a2.layers.test(n2.layers) && Jt2(a2, e2, n2, o2, l3, c3);
        }
      }
      function Jt2(t2, e2, n2, i2, r2, s2) {
        t2.onBeforeRender(M2, e2, n2, i2, r2, s2), t2.modelViewMatrix.multiplyMatrices(n2.matrixWorldInverse, t2.matrixWorld), t2.normalMatrix.getNormalMatrix(t2.modelViewMatrix), r2.onBeforeRender(M2, e2, n2, i2, t2, s2), true === r2.transparent && 2 === r2.side && false === r2.forceSinglePass ? (r2.side = d, r2.needsUpdate = true, M2.renderBufferDirect(n2, e2, i2, r2, t2, s2), r2.side = u, r2.needsUpdate = true, M2.renderBufferDirect(n2, e2, i2, r2, t2, s2), r2.side = 2) : M2.renderBufferDirect(n2, e2, i2, r2, t2, s2), t2.onAfterRender(M2, e2, n2, i2, r2, s2);
      }
      function Kt2(t2, e2, n2) {
        true !== e2.isScene && (e2 = Y);
        const i2 = et2.get(t2), r2 = v.state.lights, s2 = v.state.shadowsArray, a2 = r2.state.version, o2 = lt2.getParameters(t2, r2.state, s2, e2, n2), l3 = lt2.getProgramCacheKey(o2);
        let c3 = i2.programs;
        i2.environment = t2.isMeshStandardMaterial ? e2.environment : null, i2.fog = e2.fog, i2.envMap = (t2.isMeshStandardMaterial ? rt2 : it2).get(t2.envMap || i2.environment), void 0 === c3 && (t2.addEventListener("dispose", Ft), c3 = /* @__PURE__ */ new Map(), i2.programs = c3);
        let h3 = c3.get(l3);
        if (void 0 !== h3) {
          if (i2.currentProgram === h3 && i2.lightsStateVersion === a2) return Qt2(t2, o2), h3;
        } else o2.uniforms = lt2.getUniforms(t2), t2.onBuild(n2, o2, M2), t2.onBeforeCompile(o2, M2), h3 = lt2.acquireProgram(o2, l3), c3.set(l3, h3), i2.uniforms = o2.uniforms;
        const u2 = i2.uniforms;
        return (t2.isShaderMaterial || t2.isRawShaderMaterial) && true !== t2.clipping || (u2.clippingPlanes = dt2.uniform), Qt2(t2, o2), i2.needsLights = function(t3) {
          return t3.isMeshLambertMaterial || t3.isMeshToonMaterial || t3.isMeshPhongMaterial || t3.isMeshStandardMaterial || t3.isShadowMaterial || t3.isShaderMaterial && true === t3.lights;
        }(t2), i2.lightsStateVersion = a2, i2.needsLights && (u2.ambientLightColor.value = r2.state.ambient, u2.lightProbe.value = r2.state.probe, u2.directionalLights.value = r2.state.directional, u2.directionalLightShadows.value = r2.state.directionalShadow, u2.spotLights.value = r2.state.spot, u2.spotLightShadows.value = r2.state.spotShadow, u2.rectAreaLights.value = r2.state.rectArea, u2.ltc_1.value = r2.state.rectAreaLTC1, u2.ltc_2.value = r2.state.rectAreaLTC2, u2.pointLights.value = r2.state.point, u2.pointLightShadows.value = r2.state.pointShadow, u2.hemisphereLights.value = r2.state.hemi, u2.directionalShadowMap.value = r2.state.directionalShadowMap, u2.directionalShadowMatrix.value = r2.state.directionalShadowMatrix, u2.spotShadowMap.value = r2.state.spotShadowMap, u2.spotLightMatrix.value = r2.state.spotLightMatrix, u2.spotLightMap.value = r2.state.spotLightMap, u2.pointShadowMap.value = r2.state.pointShadowMap, u2.pointShadowMatrix.value = r2.state.pointShadowMatrix), i2.currentProgram = h3, i2.uniformsList = null, h3;
      }
      function $t2(t2) {
        if (null === t2.uniformsList) {
          const e2 = t2.currentProgram.getUniforms();
          t2.uniformsList = il.seqWithValue(e2.seq, t2.uniforms);
        }
        return t2.uniformsList;
      }
      function Qt2(t2, e2) {
        const n2 = et2.get(t2);
        n2.outputColorSpace = e2.outputColorSpace, n2.batching = e2.batching, n2.instancing = e2.instancing, n2.instancingColor = e2.instancingColor, n2.skinning = e2.skinning, n2.morphTargets = e2.morphTargets, n2.morphNormals = e2.morphNormals, n2.morphColors = e2.morphColors, n2.morphTargetsCount = e2.morphTargetsCount, n2.numClippingPlanes = e2.numClippingPlanes, n2.numIntersection = e2.numClipIntersection, n2.vertexAlphas = e2.vertexAlphas, n2.vertexTangents = e2.vertexTangents, n2.toneMapping = e2.toneMapping;
      }
      Gt.setAnimationLoop(function(t2) {
        Ht && Ht(t2);
      }), "undefined" != typeof self && Gt.setContext(self), this.setAnimationLoop = function(t2) {
        Ht = t2, Tt.setAnimationLoop(t2), null === t2 ? Gt.stop() : Gt.start();
      }, Tt.addEventListener("sessionstart", Vt2), Tt.addEventListener("sessionend", kt2), this.render = function(t2, e2) {
        if (void 0 !== e2 && true !== e2.isCamera) return void console.error("THREE.WebGLRenderer.render: camera is not an instance of THREE.Camera.");
        if (true === S) return;
        true === t2.matrixWorldAutoUpdate && t2.updateMatrixWorld(), null === e2.parent && true === e2.matrixWorldAutoUpdate && e2.updateMatrixWorld(), true === Tt.enabled && true === Tt.isPresenting && (true === Tt.cameraAutoUpdate && Tt.updateCamera(e2), e2 = Tt.getCamera()), true === t2.isScene && t2.onBeforeRender(M2, t2, e2, T), v = ut2.get(t2, y.length), v.init(), y.push(v), X.multiplyMatrices(e2.projectionMatrix, e2.matrixWorldInverse), V.setFromProjectionMatrix(X), G = this.localClippingEnabled, k = dt2.init(this.clippingPlanes, G), _ = ht2.get(t2, x.length), _.init(), x.push(_), Xt(t2, e2, 0, M2.sortObjects), _.finish(), true === M2.sortObjects && _.sort(O, F), this.info.render.frame++, true === k && dt2.beginShadows();
        const n2 = v.state.shadowsArray;
        if (pt2.render(n2, t2, e2), true === k && dt2.endShadows(), true === this.info.autoReset && this.info.reset(), mt2.render(_, t2), v.setupLights(M2._useLegacyLights), e2.isArrayCamera) {
          const n3 = e2.cameras;
          for (let e3 = 0, i2 = n3.length; e3 < i2; e3++) {
            const i3 = n3[e3];
            Yt2(_, t2, i3, i3.viewport);
          }
        } else Yt2(_, t2, e2);
        null !== T && (nt2.updateMultisampleRenderTarget(T), nt2.updateRenderTargetMipmap(T)), true === t2.isScene && t2.onAfterRender(M2, t2, e2), xt2.resetDefaultState(), w = -1, A = null, y.pop(), v = y.length > 0 ? y[y.length - 1] : null, x.pop(), _ = x.length > 0 ? x[x.length - 1] : null;
      }, this.getActiveCubeFace = function() {
        return b;
      }, this.getActiveMipmapLevel = function() {
        return E;
      }, this.getRenderTarget = function() {
        return T;
      }, this.setRenderTargetTextures = function(t2, e2, n2) {
        et2.get(t2.texture).__webglTexture = e2, et2.get(t2.depthTexture).__webglTexture = n2;
        const i2 = et2.get(t2);
        i2.__hasExternalTextures = true, i2.__hasExternalTextures && (i2.__autoAllocateDepthBuffer = void 0 === n2, i2.__autoAllocateDepthBuffer || true === J2.has("WEBGL_multisampled_render_to_texture") && (console.warn("THREE.WebGLRenderer: Render-to-texture extension was disabled because an external texture was provided"), i2.__useRenderToTexture = false));
      }, this.setRenderTargetFramebuffer = function(t2, e2) {
        const n2 = et2.get(t2);
        n2.__webglFramebuffer = e2, n2.__useDefaultFramebuffer = void 0 === e2;
      }, this.setRenderTarget = function(t2, e2 = 0, n2 = 0) {
        T = t2, b = e2, E = n2;
        let i2 = true, r2 = null, s2 = false, a2 = false;
        if (t2) {
          const o2 = et2.get(t2);
          void 0 !== o2.__useDefaultFramebuffer ? (Q2.bindFramebuffer(Mt2.FRAMEBUFFER, null), i2 = false) : void 0 === o2.__webglFramebuffer ? nt2.setupRenderTarget(t2) : o2.__hasExternalTextures && nt2.rebindTextures(t2, et2.get(t2.texture).__webglTexture, et2.get(t2.depthTexture).__webglTexture);
          const l3 = t2.texture;
          (l3.isData3DTexture || l3.isDataArrayTexture || l3.isCompressedArrayTexture) && (a2 = true);
          const c3 = et2.get(t2).__webglFramebuffer;
          t2.isWebGLCubeRenderTarget ? (r2 = Array.isArray(c3[e2]) ? c3[e2][n2] : c3[e2], s2 = true) : r2 = K2.isWebGL2 && t2.samples > 0 && false === nt2.useMultisampledRTT(t2) ? et2.get(t2).__webglMultisampledFramebuffer : Array.isArray(c3) ? c3[n2] : c3, R.copy(t2.viewport), C.copy(t2.scissor), P2 = t2.scissorTest;
        } else R.copy(B).multiplyScalar(D).floor(), C.copy(z).multiplyScalar(D).floor(), P2 = H;
        if (Q2.bindFramebuffer(Mt2.FRAMEBUFFER, r2) && K2.drawBuffers && i2 && Q2.drawBuffers(t2, r2), Q2.viewport(R), Q2.scissor(C), Q2.setScissorTest(P2), s2) {
          const i3 = et2.get(t2.texture);
          Mt2.framebufferTexture2D(Mt2.FRAMEBUFFER, Mt2.COLOR_ATTACHMENT0, Mt2.TEXTURE_CUBE_MAP_POSITIVE_X + e2, i3.__webglTexture, n2);
        } else if (a2) {
          const i3 = et2.get(t2.texture), r3 = e2 || 0;
          Mt2.framebufferTextureLayer(Mt2.FRAMEBUFFER, Mt2.COLOR_ATTACHMENT0, i3.__webglTexture, n2 || 0, r3);
        }
        w = -1;
      }, this.readRenderTargetPixels = function(t2, e2, n2, i2, r2, s2, a2) {
        if (!t2 || !t2.isWebGLRenderTarget) return void console.error("THREE.WebGLRenderer.readRenderTargetPixels: renderTarget is not THREE.WebGLRenderTarget.");
        let o2 = et2.get(t2).__webglFramebuffer;
        if (t2.isWebGLCubeRenderTarget && void 0 !== a2 && (o2 = o2[a2]), o2) {
          Q2.bindFramebuffer(Mt2.FRAMEBUFFER, o2);
          try {
            const a3 = t2.texture, o3 = a3.format, l3 = a3.type;
            if (o3 !== Bt && vt.convert(o3) !== Mt2.getParameter(Mt2.IMPLEMENTATION_COLOR_READ_FORMAT)) return void console.error("THREE.WebGLRenderer.readRenderTargetPixels: renderTarget is not in RGBA or implementation defined format.");
            const c3 = l3 === Ut && (J2.has("EXT_color_buffer_half_float") || K2.isWebGL2 && J2.has("EXT_color_buffer_float"));
            if (!(l3 === wt || vt.convert(l3) === Mt2.getParameter(Mt2.IMPLEMENTATION_COLOR_READ_TYPE) || l3 === It && (K2.isWebGL2 || J2.has("OES_texture_float") || J2.has("WEBGL_color_buffer_float")) || c3)) return void console.error("THREE.WebGLRenderer.readRenderTargetPixels: renderTarget is not in UnsignedByteType or implementation defined type.");
            e2 >= 0 && e2 <= t2.width - i2 && n2 >= 0 && n2 <= t2.height - r2 && Mt2.readPixels(e2, n2, i2, r2, vt.convert(o3), vt.convert(l3), s2);
          } finally {
            const t3 = null !== T ? et2.get(T).__webglFramebuffer : null;
            Q2.bindFramebuffer(Mt2.FRAMEBUFFER, t3);
          }
        }
      }, this.copyFramebufferToTexture = function(t2, e2, n2 = 0) {
        const i2 = Math.pow(2, -n2), r2 = Math.floor(e2.image.width * i2), s2 = Math.floor(e2.image.height * i2);
        nt2.setTexture2D(e2, 0), Mt2.copyTexSubImage2D(Mt2.TEXTURE_2D, n2, 0, 0, t2.x, t2.y, r2, s2), Q2.unbindTexture();
      }, this.copyTextureToTexture = function(t2, e2, n2, i2 = 0) {
        const r2 = e2.image.width, s2 = e2.image.height, a2 = vt.convert(n2.format), o2 = vt.convert(n2.type);
        nt2.setTexture2D(n2, 0), Mt2.pixelStorei(Mt2.UNPACK_FLIP_Y_WEBGL, n2.flipY), Mt2.pixelStorei(Mt2.UNPACK_PREMULTIPLY_ALPHA_WEBGL, n2.premultiplyAlpha), Mt2.pixelStorei(Mt2.UNPACK_ALIGNMENT, n2.unpackAlignment), e2.isDataTexture ? Mt2.texSubImage2D(Mt2.TEXTURE_2D, i2, t2.x, t2.y, r2, s2, a2, o2, e2.image.data) : e2.isCompressedTexture ? Mt2.compressedTexSubImage2D(Mt2.TEXTURE_2D, i2, t2.x, t2.y, e2.mipmaps[0].width, e2.mipmaps[0].height, a2, e2.mipmaps[0].data) : Mt2.texSubImage2D(Mt2.TEXTURE_2D, i2, t2.x, t2.y, a2, o2, e2.image), 0 === i2 && n2.generateMipmaps && Mt2.generateMipmap(Mt2.TEXTURE_2D), Q2.unbindTexture();
      }, this.copyTextureToTexture3D = function(t2, e2, n2, i2, r2 = 0) {
        if (M2.isWebGL1Renderer) return void console.warn("THREE.WebGLRenderer.copyTextureToTexture3D: can only be used with WebGL2.");
        const s2 = t2.max.x - t2.min.x + 1, a2 = t2.max.y - t2.min.y + 1, o2 = t2.max.z - t2.min.z + 1, l3 = vt.convert(i2.format), c3 = vt.convert(i2.type);
        let h3;
        if (i2.isData3DTexture) nt2.setTexture3D(i2, 0), h3 = Mt2.TEXTURE_3D;
        else {
          if (!i2.isDataArrayTexture && !i2.isCompressedArrayTexture) return void console.warn("THREE.WebGLRenderer.copyTextureToTexture3D: only supports THREE.DataTexture3D and THREE.DataTexture2DArray.");
          nt2.setTexture2DArray(i2, 0), h3 = Mt2.TEXTURE_2D_ARRAY;
        }
        Mt2.pixelStorei(Mt2.UNPACK_FLIP_Y_WEBGL, i2.flipY), Mt2.pixelStorei(Mt2.UNPACK_PREMULTIPLY_ALPHA_WEBGL, i2.premultiplyAlpha), Mt2.pixelStorei(Mt2.UNPACK_ALIGNMENT, i2.unpackAlignment);
        const u2 = Mt2.getParameter(Mt2.UNPACK_ROW_LENGTH), d2 = Mt2.getParameter(Mt2.UNPACK_IMAGE_HEIGHT), p3 = Mt2.getParameter(Mt2.UNPACK_SKIP_PIXELS), m2 = Mt2.getParameter(Mt2.UNPACK_SKIP_ROWS), f2 = Mt2.getParameter(Mt2.UNPACK_SKIP_IMAGES), g2 = n2.isCompressedTexture ? n2.mipmaps[r2] : n2.image;
        Mt2.pixelStorei(Mt2.UNPACK_ROW_LENGTH, g2.width), Mt2.pixelStorei(Mt2.UNPACK_IMAGE_HEIGHT, g2.height), Mt2.pixelStorei(Mt2.UNPACK_SKIP_PIXELS, t2.min.x), Mt2.pixelStorei(Mt2.UNPACK_SKIP_ROWS, t2.min.y), Mt2.pixelStorei(Mt2.UNPACK_SKIP_IMAGES, t2.min.z), n2.isDataTexture || n2.isData3DTexture ? Mt2.texSubImage3D(h3, r2, e2.x, e2.y, e2.z, s2, a2, o2, l3, c3, g2.data) : n2.isCompressedArrayTexture ? (console.warn("THREE.WebGLRenderer.copyTextureToTexture3D: untested support for compressed srcTexture."), Mt2.compressedTexSubImage3D(h3, r2, e2.x, e2.y, e2.z, s2, a2, o2, l3, g2.data)) : Mt2.texSubImage3D(h3, r2, e2.x, e2.y, e2.z, s2, a2, o2, l3, c3, g2), Mt2.pixelStorei(Mt2.UNPACK_ROW_LENGTH, u2), Mt2.pixelStorei(Mt2.UNPACK_IMAGE_HEIGHT, d2), Mt2.pixelStorei(Mt2.UNPACK_SKIP_PIXELS, p3), Mt2.pixelStorei(Mt2.UNPACK_SKIP_ROWS, m2), Mt2.pixelStorei(Mt2.UNPACK_SKIP_IMAGES, f2), 0 === r2 && i2.generateMipmaps && Mt2.generateMipmap(h3), Q2.unbindTexture();
      }, this.initTexture = function(t2) {
        t2.isCubeTexture ? nt2.setTextureCube(t2, 0) : t2.isData3DTexture ? nt2.setTexture3D(t2, 0) : t2.isDataArrayTexture || t2.isCompressedArrayTexture ? nt2.setTexture2DArray(t2, 0) : nt2.setTexture2D(t2, 0), Q2.unbindTexture();
      }, this.resetState = function() {
        b = 0, E = 0, T = null, Q2.reset(), xt2.reset();
      }, "undefined" != typeof __THREE_DEVTOOLS__ && __THREE_DEVTOOLS__.dispatchEvent(new CustomEvent("observe", { detail: this }));
    }
    get coordinateSystem() {
      return Bn;
    }
    get outputColorSpace() {
      return this._outputColorSpace;
    }
    set outputColorSpace(t2) {
      this._outputColorSpace = t2;
      const e = this.getContext();
      e.drawingBufferColorSpace = t2 === Ze ? "display-p3" : "srgb", e.unpackColorSpace = mi.workingColorSpace === Je ? "display-p3" : "srgb";
    }
    get outputEncoding() {
      return console.warn("THREE.WebGLRenderer: Property .outputEncoding has been removed. Use .outputColorSpace instead."), this.outputColorSpace === qe ? Ve : He;
    }
    set outputEncoding(t2) {
      console.warn("THREE.WebGLRenderer: Property .outputEncoding has been removed. Use .outputColorSpace instead."), this.outputColorSpace = t2 === Ve ? qe : Ye;
    }
    get useLegacyLights() {
      return console.warn("THREE.WebGLRenderer: The property .useLegacyLights has been deprecated. Migrate your lighting according to the following guide: https://discourse.threejs.org/t/updates-to-lighting-in-three-js-r155/53733."), this._useLegacyLights;
    }
    set useLegacyLights(t2) {
      console.warn("THREE.WebGLRenderer: The property .useLegacyLights has been deprecated. Migrate your lighting according to the following guide: https://discourse.threejs.org/t/updates-to-lighting-in-three-js-r155/53733."), this._useLegacyLights = t2;
    }
  };
  var Kl = class extends Jl {
  };
  Kl.prototype.isWebGL1Renderer = true;
  var tc = class extends Nr {
    constructor() {
      super(), this.isScene = true, this.type = "Scene", this.background = null, this.environment = null, this.fog = null, this.backgroundBlurriness = 0, this.backgroundIntensity = 1, this.overrideMaterial = null, "undefined" != typeof __THREE_DEVTOOLS__ && __THREE_DEVTOOLS__.dispatchEvent(new CustomEvent("observe", { detail: this }));
    }
    copy(t2, e) {
      return super.copy(t2, e), null !== t2.background && (this.background = t2.background.clone()), null !== t2.environment && (this.environment = t2.environment.clone()), null !== t2.fog && (this.fog = t2.fog.clone()), this.backgroundBlurriness = t2.backgroundBlurriness, this.backgroundIntensity = t2.backgroundIntensity, null !== t2.overrideMaterial && (this.overrideMaterial = t2.overrideMaterial.clone()), this.matrixAutoUpdate = t2.matrixAutoUpdate, this;
    }
    toJSON(t2) {
      const e = super.toJSON(t2);
      return null !== this.fog && (e.object.fog = this.fog.toJSON()), this.backgroundBlurriness > 0 && (e.object.backgroundBlurriness = this.backgroundBlurriness), 1 !== this.backgroundIntensity && (e.object.backgroundIntensity = this.backgroundIntensity), e;
    }
  };
  var nc = new Ui();
  var ac = new Ui();
  var oc = new Ui();
  var lc = new Ui();
  var cc = new ti();
  var hc = new ti();
  var uc = new cr();
  var dc = new Ui();
  var pc = new Ui();
  var mc = new Ui();
  var fc = new ti();
  var gc = new ti();
  var _c = new ti();
  var yc = new Ui();
  var Mc = new Ui();
  var bc = new Ui();
  var Ec = new Ei();
  var Tc = new Ei();
  var wc = new Ui();
  var Ac = new cr();
  var Rc = new Ui();
  var Cc = new tr();
  var Pc = new cr();
  var Lc = new lr();
  var Dc = new cr();
  var Oc = new cr();
  var Bc = class extends cs {
    constructor(t2, e, n, i = 1) {
      super(t2, e, n), this.isInstancedBufferAttribute = true, this.meshPerAttribute = i;
    }
    copy(t2) {
      return super.copy(t2), this.meshPerAttribute = t2.meshPerAttribute, this;
    }
    toJSON() {
      const t2 = super.toJSON();
      return t2.meshPerAttribute = this.meshPerAttribute, t2.isInstancedBufferAttribute = true, t2;
    }
  };
  var zc = new cr();
  var Hc = new cr();
  var Vc = [];
  var kc = new Oi();
  var Gc = new cr();
  var Wc = new Xs();
  var Xc = new tr();
  var jc = class extends Xs {
    constructor(t2, e, n) {
      super(t2, e), this.isInstancedMesh = true, this.instanceMatrix = new Bc(new Float32Array(16 * n), 16), this.instanceColor = null, this.count = n, this.boundingBox = null, this.boundingSphere = null;
      for (let t3 = 0; t3 < n; t3++) this.setMatrixAt(t3, Gc);
    }
    computeBoundingBox() {
      const t2 = this.geometry, e = this.count;
      null === this.boundingBox && (this.boundingBox = new Oi()), null === t2.boundingBox && t2.computeBoundingBox(), this.boundingBox.makeEmpty();
      for (let n = 0; n < e; n++) this.getMatrixAt(n, zc), kc.copy(t2.boundingBox).applyMatrix4(zc), this.boundingBox.union(kc);
    }
    computeBoundingSphere() {
      const t2 = this.geometry, e = this.count;
      null === this.boundingSphere && (this.boundingSphere = new tr()), null === t2.boundingSphere && t2.computeBoundingSphere(), this.boundingSphere.makeEmpty();
      for (let n = 0; n < e; n++) this.getMatrixAt(n, zc), Xc.copy(t2.boundingSphere).applyMatrix4(zc), this.boundingSphere.union(Xc);
    }
    copy(t2, e) {
      return super.copy(t2, e), this.instanceMatrix.copy(t2.instanceMatrix), null !== t2.instanceColor && (this.instanceColor = t2.instanceColor.clone()), this.count = t2.count, null !== t2.boundingBox && (this.boundingBox = t2.boundingBox.clone()), null !== t2.boundingSphere && (this.boundingSphere = t2.boundingSphere.clone()), this;
    }
    getColorAt(t2, e) {
      e.fromArray(this.instanceColor.array, 3 * t2);
    }
    getMatrixAt(t2, e) {
      e.fromArray(this.instanceMatrix.array, 16 * t2);
    }
    raycast(t2, e) {
      const n = this.matrixWorld, i = this.count;
      if (Wc.geometry = this.geometry, Wc.material = this.material, void 0 !== Wc.material && (null === this.boundingSphere && this.computeBoundingSphere(), Xc.copy(this.boundingSphere), Xc.applyMatrix4(n), false !== t2.ray.intersectsSphere(Xc))) for (let r = 0; r < i; r++) {
        this.getMatrixAt(r, zc), Hc.multiplyMatrices(n, zc), Wc.matrixWorld = Hc, Wc.raycast(t2, Vc);
        for (let t3 = 0, n2 = Vc.length; t3 < n2; t3++) {
          const n3 = Vc[t3];
          n3.instanceId = r, n3.object = this, e.push(n3);
        }
        Vc.length = 0;
      }
    }
    setColorAt(t2, e) {
      null === this.instanceColor && (this.instanceColor = new Bc(new Float32Array(3 * this.instanceMatrix.count), 3)), e.toArray(this.instanceColor.array, 3 * t2);
    }
    setMatrixAt(t2, e) {
      e.toArray(this.instanceMatrix.array, 16 * t2);
    }
    updateMorphTargets() {
    }
    dispose() {
      this.dispatchEvent({ type: "dispose" });
    }
  };
  var Zc = class {
    constructor() {
      this.index = 0, this.pool = [], this.list = [];
    }
    push(t2, e) {
      const n = this.pool, i = this.list;
      this.index >= n.length && n.push({ start: -1, count: -1, z: -1 });
      const r = n[this.index];
      i.push(r), this.index++, r.start = t2.start, r.count = t2.count, r.z = e;
    }
    reset() {
      this.list.length = 0, this.index = 0;
    }
  };
  var Kc = new cr();
  var $c = new cr();
  var Qc = new cr();
  var th = new cr();
  var eh = new ua();
  var nh = new Oi();
  var ih = new tr();
  var rh = new Ui();
  var sh = new Zc();
  var ah = new Xs();
  var uh = new Ui();
  var dh = new Ui();
  var ph = new cr();
  var mh = new lr();
  var fh = new tr();
  var _h = new Ui();
  var vh = new Ui();
  var Sh = new cr();
  var bh = new lr();
  var Eh = new tr();
  var Th = new Ui();
  var Nh = class {
    constructor() {
      this.type = "Curve", this.arcLengthDivisions = 200;
    }
    getPoint() {
      return console.warn("THREE.Curve: .getPoint() not implemented."), null;
    }
    getPointAt(t2, e) {
      const n = this.getUtoTmapping(t2);
      return this.getPoint(n, e);
    }
    getPoints(t2 = 5) {
      const e = [];
      for (let n = 0; n <= t2; n++) e.push(this.getPoint(n / t2));
      return e;
    }
    getSpacedPoints(t2 = 5) {
      const e = [];
      for (let n = 0; n <= t2; n++) e.push(this.getPointAt(n / t2));
      return e;
    }
    getLength() {
      const t2 = this.getLengths();
      return t2[t2.length - 1];
    }
    getLengths(t2 = this.arcLengthDivisions) {
      if (this.cacheArcLengths && this.cacheArcLengths.length === t2 + 1 && !this.needsUpdate) return this.cacheArcLengths;
      this.needsUpdate = false;
      const e = [];
      let n, i = this.getPoint(0), r = 0;
      e.push(0);
      for (let s = 1; s <= t2; s++) n = this.getPoint(s / t2), r += n.distanceTo(i), e.push(r), i = n;
      return this.cacheArcLengths = e, e;
    }
    updateArcLengths() {
      this.needsUpdate = true, this.getLengths();
    }
    getUtoTmapping(t2, e) {
      const n = this.getLengths();
      let i = 0;
      const r = n.length;
      let s;
      s = e || t2 * n[r - 1];
      let a, o = 0, l2 = r - 1;
      for (; o <= l2; ) if (i = Math.floor(o + (l2 - o) / 2), a = n[i] - s, a < 0) o = i + 1;
      else {
        if (!(a > 0)) {
          l2 = i;
          break;
        }
        l2 = i - 1;
      }
      if (i = l2, n[i] === s) return i / (r - 1);
      const c2 = n[i];
      return (i + (s - c2) / (n[i + 1] - c2)) / (r - 1);
    }
    getTangent(t2, e) {
      const n = 1e-4;
      let i = t2 - n, r = t2 + n;
      i < 0 && (i = 0), r > 1 && (r = 1);
      const s = this.getPoint(i), a = this.getPoint(r), o = e || (s.isVector2 ? new ti() : new Ui());
      return o.copy(a).sub(s).normalize(), o;
    }
    getTangentAt(t2, e) {
      const n = this.getUtoTmapping(t2);
      return this.getTangent(n, e);
    }
    computeFrenetFrames(t2, e) {
      const n = new Ui(), i = [], r = [], s = [], a = new Ui(), o = new cr();
      for (let e2 = 0; e2 <= t2; e2++) {
        const n2 = e2 / t2;
        i[e2] = this.getTangentAt(n2, new Ui());
      }
      r[0] = new Ui(), s[0] = new Ui();
      let l2 = Number.MAX_VALUE;
      const c2 = Math.abs(i[0].x), h2 = Math.abs(i[0].y), u2 = Math.abs(i[0].z);
      c2 <= l2 && (l2 = c2, n.set(1, 0, 0)), h2 <= l2 && (l2 = h2, n.set(0, 1, 0)), u2 <= l2 && n.set(0, 0, 1), a.crossVectors(i[0], n).normalize(), r[0].crossVectors(i[0], a), s[0].crossVectors(i[0], r[0]);
      for (let e2 = 1; e2 <= t2; e2++) {
        if (r[e2] = r[e2 - 1].clone(), s[e2] = s[e2 - 1].clone(), a.crossVectors(i[e2 - 1], i[e2]), a.length() > Number.EPSILON) {
          a.normalize();
          const t3 = Math.acos(jn(i[e2 - 1].dot(i[e2]), -1, 1));
          r[e2].applyMatrix4(o.makeRotationAxis(a, t3));
        }
        s[e2].crossVectors(i[e2], r[e2]);
      }
      if (true === e) {
        let e2 = Math.acos(jn(r[0].dot(r[t2]), -1, 1));
        e2 /= t2, i[0].dot(a.crossVectors(r[0], r[t2])) > 0 && (e2 = -e2);
        for (let n2 = 1; n2 <= t2; n2++) r[n2].applyMatrix4(o.makeRotationAxis(i[n2], e2 * n2)), s[n2].crossVectors(i[n2], r[n2]);
      }
      return { tangents: i, normals: r, binormals: s };
    }
    clone() {
      return new this.constructor().copy(this);
    }
    copy(t2) {
      return this.arcLengthDivisions = t2.arcLengthDivisions, this;
    }
    toJSON() {
      const t2 = { metadata: { version: 4.6, type: "Curve", generator: "Curve.toJSON" } };
      return t2.arcLengthDivisions = this.arcLengthDivisions, t2.type = this.type, t2;
    }
    fromJSON(t2) {
      return this.arcLengthDivisions = t2.arcLengthDivisions, this;
    }
  };
  var Dh = class extends Nh {
    constructor(t2 = 0, e = 0, n = 1, i = 1, r = 0, s = 2 * Math.PI, a = false, o = 0) {
      super(), this.isEllipseCurve = true, this.type = "EllipseCurve", this.aX = t2, this.aY = e, this.xRadius = n, this.yRadius = i, this.aStartAngle = r, this.aEndAngle = s, this.aClockwise = a, this.aRotation = o;
    }
    getPoint(t2, e) {
      const n = e || new ti(), i = 2 * Math.PI;
      let r = this.aEndAngle - this.aStartAngle;
      const s = Math.abs(r) < Number.EPSILON;
      for (; r < 0; ) r += i;
      for (; r > i; ) r -= i;
      r < Number.EPSILON && (r = s ? 0 : i), true !== this.aClockwise || s || (r === i ? r = -i : r -= i);
      const a = this.aStartAngle + t2 * r;
      let o = this.aX + this.xRadius * Math.cos(a), l2 = this.aY + this.yRadius * Math.sin(a);
      if (0 !== this.aRotation) {
        const t3 = Math.cos(this.aRotation), e2 = Math.sin(this.aRotation), n2 = o - this.aX, i2 = l2 - this.aY;
        o = n2 * t3 - i2 * e2 + this.aX, l2 = n2 * e2 + i2 * t3 + this.aY;
      }
      return n.set(o, l2);
    }
    copy(t2) {
      return super.copy(t2), this.aX = t2.aX, this.aY = t2.aY, this.xRadius = t2.xRadius, this.yRadius = t2.yRadius, this.aStartAngle = t2.aStartAngle, this.aEndAngle = t2.aEndAngle, this.aClockwise = t2.aClockwise, this.aRotation = t2.aRotation, this;
    }
    toJSON() {
      const t2 = super.toJSON();
      return t2.aX = this.aX, t2.aY = this.aY, t2.xRadius = this.xRadius, t2.yRadius = this.yRadius, t2.aStartAngle = this.aStartAngle, t2.aEndAngle = this.aEndAngle, t2.aClockwise = this.aClockwise, t2.aRotation = this.aRotation, t2;
    }
    fromJSON(t2) {
      return super.fromJSON(t2), this.aX = t2.aX, this.aY = t2.aY, this.xRadius = t2.xRadius, this.yRadius = t2.yRadius, this.aStartAngle = t2.aStartAngle, this.aEndAngle = t2.aEndAngle, this.aClockwise = t2.aClockwise, this.aRotation = t2.aRotation, this;
    }
  };
  var Oh = class extends Dh {
    constructor(t2, e, n, i, r, s) {
      super(t2, e, n, n, i, r, s), this.isArcCurve = true, this.type = "ArcCurve";
    }
  };
  function Fh() {
    let t2 = 0, e = 0, n = 0, i = 0;
    function r(r2, s, a, o) {
      t2 = r2, e = a, n = -3 * r2 + 3 * s - 2 * a - o, i = 2 * r2 - 2 * s + a + o;
    }
    return { initCatmullRom: function(t3, e2, n2, i2, s) {
      r(e2, n2, s * (n2 - t3), s * (i2 - e2));
    }, initNonuniformCatmullRom: function(t3, e2, n2, i2, s, a, o) {
      let l2 = (e2 - t3) / s - (n2 - t3) / (s + a) + (n2 - e2) / a, c2 = (n2 - e2) / a - (i2 - e2) / (a + o) + (i2 - n2) / o;
      l2 *= a, c2 *= a, r(e2, n2, l2, c2);
    }, calc: function(r2) {
      const s = r2 * r2;
      return t2 + e * r2 + n * s + i * (s * r2);
    } };
  }
  var Bh = new Ui();
  var zh = new Fh();
  var Hh = new Fh();
  var Vh = new Fh();
  var kh = class extends Nh {
    constructor(t2 = [], e = false, n = "centripetal", i = 0.5) {
      super(), this.isCatmullRomCurve3 = true, this.type = "CatmullRomCurve3", this.points = t2, this.closed = e, this.curveType = n, this.tension = i;
    }
    getPoint(t2, e = new Ui()) {
      const n = e, i = this.points, r = i.length, s = (r - (this.closed ? 0 : 1)) * t2;
      let a, o, l2 = Math.floor(s), c2 = s - l2;
      this.closed ? l2 += l2 > 0 ? 0 : (Math.floor(Math.abs(l2) / r) + 1) * r : 0 === c2 && l2 === r - 1 && (l2 = r - 2, c2 = 1), this.closed || l2 > 0 ? a = i[(l2 - 1) % r] : (Bh.subVectors(i[0], i[1]).add(i[0]), a = Bh);
      const h2 = i[l2 % r], u2 = i[(l2 + 1) % r];
      if (this.closed || l2 + 2 < r ? o = i[(l2 + 2) % r] : (Bh.subVectors(i[r - 1], i[r - 2]).add(i[r - 1]), o = Bh), "centripetal" === this.curveType || "chordal" === this.curveType) {
        const t3 = "chordal" === this.curveType ? 0.5 : 0.25;
        let e2 = Math.pow(a.distanceToSquared(h2), t3), n2 = Math.pow(h2.distanceToSquared(u2), t3), i2 = Math.pow(u2.distanceToSquared(o), t3);
        n2 < 1e-4 && (n2 = 1), e2 < 1e-4 && (e2 = n2), i2 < 1e-4 && (i2 = n2), zh.initNonuniformCatmullRom(a.x, h2.x, u2.x, o.x, e2, n2, i2), Hh.initNonuniformCatmullRom(a.y, h2.y, u2.y, o.y, e2, n2, i2), Vh.initNonuniformCatmullRom(a.z, h2.z, u2.z, o.z, e2, n2, i2);
      } else "catmullrom" === this.curveType && (zh.initCatmullRom(a.x, h2.x, u2.x, o.x, this.tension), Hh.initCatmullRom(a.y, h2.y, u2.y, o.y, this.tension), Vh.initCatmullRom(a.z, h2.z, u2.z, o.z, this.tension));
      return n.set(zh.calc(c2), Hh.calc(c2), Vh.calc(c2)), n;
    }
    copy(t2) {
      super.copy(t2), this.points = [];
      for (let e = 0, n = t2.points.length; e < n; e++) {
        const n2 = t2.points[e];
        this.points.push(n2.clone());
      }
      return this.closed = t2.closed, this.curveType = t2.curveType, this.tension = t2.tension, this;
    }
    toJSON() {
      const t2 = super.toJSON();
      t2.points = [];
      for (let e = 0, n = this.points.length; e < n; e++) {
        const n2 = this.points[e];
        t2.points.push(n2.toArray());
      }
      return t2.closed = this.closed, t2.curveType = this.curveType, t2.tension = this.tension, t2;
    }
    fromJSON(t2) {
      super.fromJSON(t2), this.points = [];
      for (let e = 0, n = t2.points.length; e < n; e++) {
        const n2 = t2.points[e];
        this.points.push(new Ui().fromArray(n2));
      }
      return this.closed = t2.closed, this.curveType = t2.curveType, this.tension = t2.tension, this;
    }
  };
  function Gh(t2, e, n, i, r) {
    const s = 0.5 * (i - e), a = 0.5 * (r - n), o = t2 * t2;
    return (2 * n - 2 * i + s + a) * (t2 * o) + (-3 * n + 3 * i - 2 * s - a) * o + s * t2 + n;
  }
  function Wh(t2, e, n, i) {
    return function(t3, e2) {
      const n2 = 1 - t3;
      return n2 * n2 * e2;
    }(t2, e) + function(t3, e2) {
      return 2 * (1 - t3) * t3 * e2;
    }(t2, n) + function(t3, e2) {
      return t3 * t3 * e2;
    }(t2, i);
  }
  function Xh(t2, e, n, i, r) {
    return function(t3, e2) {
      const n2 = 1 - t3;
      return n2 * n2 * n2 * e2;
    }(t2, e) + function(t3, e2) {
      const n2 = 1 - t3;
      return 3 * n2 * n2 * t3 * e2;
    }(t2, n) + function(t3, e2) {
      return 3 * (1 - t3) * t3 * t3 * e2;
    }(t2, i) + function(t3, e2) {
      return t3 * t3 * t3 * e2;
    }(t2, r);
  }
  var jh = class extends Nh {
    constructor(t2 = new ti(), e = new ti(), n = new ti(), i = new ti()) {
      super(), this.isCubicBezierCurve = true, this.type = "CubicBezierCurve", this.v0 = t2, this.v1 = e, this.v2 = n, this.v3 = i;
    }
    getPoint(t2, e = new ti()) {
      const n = e, i = this.v0, r = this.v1, s = this.v2, a = this.v3;
      return n.set(Xh(t2, i.x, r.x, s.x, a.x), Xh(t2, i.y, r.y, s.y, a.y)), n;
    }
    copy(t2) {
      return super.copy(t2), this.v0.copy(t2.v0), this.v1.copy(t2.v1), this.v2.copy(t2.v2), this.v3.copy(t2.v3), this;
    }
    toJSON() {
      const t2 = super.toJSON();
      return t2.v0 = this.v0.toArray(), t2.v1 = this.v1.toArray(), t2.v2 = this.v2.toArray(), t2.v3 = this.v3.toArray(), t2;
    }
    fromJSON(t2) {
      return super.fromJSON(t2), this.v0.fromArray(t2.v0), this.v1.fromArray(t2.v1), this.v2.fromArray(t2.v2), this.v3.fromArray(t2.v3), this;
    }
  };
  var qh = class extends Nh {
    constructor(t2 = new Ui(), e = new Ui(), n = new Ui(), i = new Ui()) {
      super(), this.isCubicBezierCurve3 = true, this.type = "CubicBezierCurve3", this.v0 = t2, this.v1 = e, this.v2 = n, this.v3 = i;
    }
    getPoint(t2, e = new Ui()) {
      const n = e, i = this.v0, r = this.v1, s = this.v2, a = this.v3;
      return n.set(Xh(t2, i.x, r.x, s.x, a.x), Xh(t2, i.y, r.y, s.y, a.y), Xh(t2, i.z, r.z, s.z, a.z)), n;
    }
    copy(t2) {
      return super.copy(t2), this.v0.copy(t2.v0), this.v1.copy(t2.v1), this.v2.copy(t2.v2), this.v3.copy(t2.v3), this;
    }
    toJSON() {
      const t2 = super.toJSON();
      return t2.v0 = this.v0.toArray(), t2.v1 = this.v1.toArray(), t2.v2 = this.v2.toArray(), t2.v3 = this.v3.toArray(), t2;
    }
    fromJSON(t2) {
      return super.fromJSON(t2), this.v0.fromArray(t2.v0), this.v1.fromArray(t2.v1), this.v2.fromArray(t2.v2), this.v3.fromArray(t2.v3), this;
    }
  };
  var Yh = class extends Nh {
    constructor(t2 = new ti(), e = new ti()) {
      super(), this.isLineCurve = true, this.type = "LineCurve", this.v1 = t2, this.v2 = e;
    }
    getPoint(t2, e = new ti()) {
      const n = e;
      return 1 === t2 ? n.copy(this.v2) : (n.copy(this.v2).sub(this.v1), n.multiplyScalar(t2).add(this.v1)), n;
    }
    getPointAt(t2, e) {
      return this.getPoint(t2, e);
    }
    getTangent(t2, e = new ti()) {
      return e.subVectors(this.v2, this.v1).normalize();
    }
    getTangentAt(t2, e) {
      return this.getTangent(t2, e);
    }
    copy(t2) {
      return super.copy(t2), this.v1.copy(t2.v1), this.v2.copy(t2.v2), this;
    }
    toJSON() {
      const t2 = super.toJSON();
      return t2.v1 = this.v1.toArray(), t2.v2 = this.v2.toArray(), t2;
    }
    fromJSON(t2) {
      return super.fromJSON(t2), this.v1.fromArray(t2.v1), this.v2.fromArray(t2.v2), this;
    }
  };
  var Zh = class extends Nh {
    constructor(t2 = new Ui(), e = new Ui()) {
      super(), this.isLineCurve3 = true, this.type = "LineCurve3", this.v1 = t2, this.v2 = e;
    }
    getPoint(t2, e = new Ui()) {
      const n = e;
      return 1 === t2 ? n.copy(this.v2) : (n.copy(this.v2).sub(this.v1), n.multiplyScalar(t2).add(this.v1)), n;
    }
    getPointAt(t2, e) {
      return this.getPoint(t2, e);
    }
    getTangent(t2, e = new Ui()) {
      return e.subVectors(this.v2, this.v1).normalize();
    }
    getTangentAt(t2, e) {
      return this.getTangent(t2, e);
    }
    copy(t2) {
      return super.copy(t2), this.v1.copy(t2.v1), this.v2.copy(t2.v2), this;
    }
    toJSON() {
      const t2 = super.toJSON();
      return t2.v1 = this.v1.toArray(), t2.v2 = this.v2.toArray(), t2;
    }
    fromJSON(t2) {
      return super.fromJSON(t2), this.v1.fromArray(t2.v1), this.v2.fromArray(t2.v2), this;
    }
  };
  var Jh = class extends Nh {
    constructor(t2 = new ti(), e = new ti(), n = new ti()) {
      super(), this.isQuadraticBezierCurve = true, this.type = "QuadraticBezierCurve", this.v0 = t2, this.v1 = e, this.v2 = n;
    }
    getPoint(t2, e = new ti()) {
      const n = e, i = this.v0, r = this.v1, s = this.v2;
      return n.set(Wh(t2, i.x, r.x, s.x), Wh(t2, i.y, r.y, s.y)), n;
    }
    copy(t2) {
      return super.copy(t2), this.v0.copy(t2.v0), this.v1.copy(t2.v1), this.v2.copy(t2.v2), this;
    }
    toJSON() {
      const t2 = super.toJSON();
      return t2.v0 = this.v0.toArray(), t2.v1 = this.v1.toArray(), t2.v2 = this.v2.toArray(), t2;
    }
    fromJSON(t2) {
      return super.fromJSON(t2), this.v0.fromArray(t2.v0), this.v1.fromArray(t2.v1), this.v2.fromArray(t2.v2), this;
    }
  };
  var Kh = class extends Nh {
    constructor(t2 = new Ui(), e = new Ui(), n = new Ui()) {
      super(), this.isQuadraticBezierCurve3 = true, this.type = "QuadraticBezierCurve3", this.v0 = t2, this.v1 = e, this.v2 = n;
    }
    getPoint(t2, e = new Ui()) {
      const n = e, i = this.v0, r = this.v1, s = this.v2;
      return n.set(Wh(t2, i.x, r.x, s.x), Wh(t2, i.y, r.y, s.y), Wh(t2, i.z, r.z, s.z)), n;
    }
    copy(t2) {
      return super.copy(t2), this.v0.copy(t2.v0), this.v1.copy(t2.v1), this.v2.copy(t2.v2), this;
    }
    toJSON() {
      const t2 = super.toJSON();
      return t2.v0 = this.v0.toArray(), t2.v1 = this.v1.toArray(), t2.v2 = this.v2.toArray(), t2;
    }
    fromJSON(t2) {
      return super.fromJSON(t2), this.v0.fromArray(t2.v0), this.v1.fromArray(t2.v1), this.v2.fromArray(t2.v2), this;
    }
  };
  var $h = class extends Nh {
    constructor(t2 = []) {
      super(), this.isSplineCurve = true, this.type = "SplineCurve", this.points = t2;
    }
    getPoint(t2, e = new ti()) {
      const n = e, i = this.points, r = (i.length - 1) * t2, s = Math.floor(r), a = r - s, o = i[0 === s ? s : s - 1], l2 = i[s], c2 = i[s > i.length - 2 ? i.length - 1 : s + 1], h2 = i[s > i.length - 3 ? i.length - 1 : s + 2];
      return n.set(Gh(a, o.x, l2.x, c2.x, h2.x), Gh(a, o.y, l2.y, c2.y, h2.y)), n;
    }
    copy(t2) {
      super.copy(t2), this.points = [];
      for (let e = 0, n = t2.points.length; e < n; e++) {
        const n2 = t2.points[e];
        this.points.push(n2.clone());
      }
      return this;
    }
    toJSON() {
      const t2 = super.toJSON();
      t2.points = [];
      for (let e = 0, n = this.points.length; e < n; e++) {
        const n2 = this.points[e];
        t2.points.push(n2.toArray());
      }
      return t2;
    }
    fromJSON(t2) {
      super.fromJSON(t2), this.points = [];
      for (let e = 0, n = t2.points.length; e < n; e++) {
        const n2 = t2.points[e];
        this.points.push(new ti().fromArray(n2));
      }
      return this;
    }
  };
  var Qh = Object.freeze({ __proto__: null, ArcCurve: Oh, CatmullRomCurve3: kh, CubicBezierCurve: jh, CubicBezierCurve3: qh, EllipseCurve: Dh, LineCurve: Yh, LineCurve3: Zh, QuadraticBezierCurve: Jh, QuadraticBezierCurve3: Kh, SplineCurve: $h });
  var tu = class extends Nh {
    constructor() {
      super(), this.type = "CurvePath", this.curves = [], this.autoClose = false;
    }
    add(t2) {
      this.curves.push(t2);
    }
    closePath() {
      const t2 = this.curves[0].getPoint(0), e = this.curves[this.curves.length - 1].getPoint(1);
      if (!t2.equals(e)) {
        const n = true === t2.isVector2 ? "LineCurve" : "LineCurve3";
        this.curves.push(new Qh[n](e, t2));
      }
      return this;
    }
    getPoint(t2, e) {
      const n = t2 * this.getLength(), i = this.getCurveLengths();
      let r = 0;
      for (; r < i.length; ) {
        if (i[r] >= n) {
          const t3 = i[r] - n, s = this.curves[r], a = s.getLength(), o = 0 === a ? 0 : 1 - t3 / a;
          return s.getPointAt(o, e);
        }
        r++;
      }
      return null;
    }
    getLength() {
      const t2 = this.getCurveLengths();
      return t2[t2.length - 1];
    }
    updateArcLengths() {
      this.needsUpdate = true, this.cacheLengths = null, this.getCurveLengths();
    }
    getCurveLengths() {
      if (this.cacheLengths && this.cacheLengths.length === this.curves.length) return this.cacheLengths;
      const t2 = [];
      let e = 0;
      for (let n = 0, i = this.curves.length; n < i; n++) e += this.curves[n].getLength(), t2.push(e);
      return this.cacheLengths = t2, t2;
    }
    getSpacedPoints(t2 = 40) {
      const e = [];
      for (let n = 0; n <= t2; n++) e.push(this.getPoint(n / t2));
      return this.autoClose && e.push(e[0]), e;
    }
    getPoints(t2 = 12) {
      const e = [];
      let n;
      for (let i = 0, r = this.curves; i < r.length; i++) {
        const s = r[i], a = s.isEllipseCurve ? 2 * t2 : s.isLineCurve || s.isLineCurve3 ? 1 : s.isSplineCurve ? t2 * s.points.length : t2, o = s.getPoints(a);
        for (let t3 = 0; t3 < o.length; t3++) {
          const i2 = o[t3];
          n && n.equals(i2) || (e.push(i2), n = i2);
        }
      }
      return this.autoClose && e.length > 1 && !e[e.length - 1].equals(e[0]) && e.push(e[0]), e;
    }
    copy(t2) {
      super.copy(t2), this.curves = [];
      for (let e = 0, n = t2.curves.length; e < n; e++) {
        const n2 = t2.curves[e];
        this.curves.push(n2.clone());
      }
      return this.autoClose = t2.autoClose, this;
    }
    toJSON() {
      const t2 = super.toJSON();
      t2.autoClose = this.autoClose, t2.curves = [];
      for (let e = 0, n = this.curves.length; e < n; e++) {
        const n2 = this.curves[e];
        t2.curves.push(n2.toJSON());
      }
      return t2;
    }
    fromJSON(t2) {
      super.fromJSON(t2), this.autoClose = t2.autoClose, this.curves = [];
      for (let e = 0, n = t2.curves.length; e < n; e++) {
        const n2 = t2.curves[e];
        this.curves.push(new Qh[n2.type]().fromJSON(n2));
      }
      return this;
    }
  };
  var eu = class extends tu {
    constructor(t2) {
      super(), this.type = "Path", this.currentPoint = new ti(), t2 && this.setFromPoints(t2);
    }
    setFromPoints(t2) {
      this.moveTo(t2[0].x, t2[0].y);
      for (let e = 1, n = t2.length; e < n; e++) this.lineTo(t2[e].x, t2[e].y);
      return this;
    }
    moveTo(t2, e) {
      return this.currentPoint.set(t2, e), this;
    }
    lineTo(t2, e) {
      const n = new Yh(this.currentPoint.clone(), new ti(t2, e));
      return this.curves.push(n), this.currentPoint.set(t2, e), this;
    }
    quadraticCurveTo(t2, e, n, i) {
      const r = new Jh(this.currentPoint.clone(), new ti(t2, e), new ti(n, i));
      return this.curves.push(r), this.currentPoint.set(n, i), this;
    }
    bezierCurveTo(t2, e, n, i, r, s) {
      const a = new jh(this.currentPoint.clone(), new ti(t2, e), new ti(n, i), new ti(r, s));
      return this.curves.push(a), this.currentPoint.set(r, s), this;
    }
    splineThru(t2) {
      const e = [this.currentPoint.clone()].concat(t2), n = new $h(e);
      return this.curves.push(n), this.currentPoint.copy(t2[t2.length - 1]), this;
    }
    arc(t2, e, n, i, r, s) {
      const a = this.currentPoint.x, o = this.currentPoint.y;
      return this.absarc(t2 + a, e + o, n, i, r, s), this;
    }
    absarc(t2, e, n, i, r, s) {
      return this.absellipse(t2, e, n, n, i, r, s), this;
    }
    ellipse(t2, e, n, i, r, s, a, o) {
      const l2 = this.currentPoint.x, c2 = this.currentPoint.y;
      return this.absellipse(t2 + l2, e + c2, n, i, r, s, a, o), this;
    }
    absellipse(t2, e, n, i, r, s, a, o) {
      const l2 = new Dh(t2, e, n, i, r, s, a, o);
      if (this.curves.length > 0) {
        const t3 = l2.getPoint(0);
        t3.equals(this.currentPoint) || this.lineTo(t3.x, t3.y);
      }
      this.curves.push(l2);
      const c2 = l2.getPoint(1);
      return this.currentPoint.copy(c2), this;
    }
    copy(t2) {
      return super.copy(t2), this.currentPoint.copy(t2.currentPoint), this;
    }
    toJSON() {
      const t2 = super.toJSON();
      return t2.currentPoint = this.currentPoint.toArray(), t2;
    }
    fromJSON(t2) {
      return super.fromJSON(t2), this.currentPoint.fromArray(t2.currentPoint), this;
    }
  };
  var nu = class _nu extends As {
    constructor(t2 = [new ti(0, -0.5), new ti(0.5, 0), new ti(0, 0.5)], e = 12, n = 0, i = 2 * Math.PI) {
      super(), this.type = "LatheGeometry", this.parameters = { points: t2, segments: e, phiStart: n, phiLength: i }, e = Math.floor(e), i = jn(i, 0, 2 * Math.PI);
      const r = [], s = [], a = [], o = [], l2 = [], c2 = 1 / e, h2 = new Ui(), u2 = new ti(), d2 = new Ui(), p2 = new Ui(), m = new Ui();
      let f = 0, g = 0;
      for (let e2 = 0; e2 <= t2.length - 1; e2++) switch (e2) {
        case 0:
          f = t2[e2 + 1].x - t2[e2].x, g = t2[e2 + 1].y - t2[e2].y, d2.x = 1 * g, d2.y = -f, d2.z = 0 * g, m.copy(d2), d2.normalize(), o.push(d2.x, d2.y, d2.z);
          break;
        case t2.length - 1:
          o.push(m.x, m.y, m.z);
          break;
        default:
          f = t2[e2 + 1].x - t2[e2].x, g = t2[e2 + 1].y - t2[e2].y, d2.x = 1 * g, d2.y = -f, d2.z = 0 * g, p2.copy(d2), d2.x += m.x, d2.y += m.y, d2.z += m.z, d2.normalize(), o.push(d2.x, d2.y, d2.z), m.copy(p2);
      }
      for (let r2 = 0; r2 <= e; r2++) {
        const d3 = n + r2 * c2 * i, p3 = Math.sin(d3), m2 = Math.cos(d3);
        for (let n2 = 0; n2 <= t2.length - 1; n2++) {
          h2.x = t2[n2].x * p3, h2.y = t2[n2].y, h2.z = t2[n2].x * m2, s.push(h2.x, h2.y, h2.z), u2.x = r2 / e, u2.y = n2 / (t2.length - 1), a.push(u2.x, u2.y);
          const i2 = o[3 * n2 + 0] * p3, c3 = o[3 * n2 + 1], d4 = o[3 * n2 + 0] * m2;
          l2.push(i2, c3, d4);
        }
      }
      for (let n2 = 0; n2 < e; n2++) for (let e2 = 0; e2 < t2.length - 1; e2++) {
        const i2 = e2 + n2 * t2.length, s2 = i2, a2 = i2 + t2.length, o2 = i2 + t2.length + 1, l3 = i2 + 1;
        r.push(s2, a2, l3), r.push(o2, l3, a2);
      }
      this.setIndex(r), this.setAttribute("position", new vs(s, 3)), this.setAttribute("uv", new vs(a, 2)), this.setAttribute("normal", new vs(l2, 3));
    }
    copy(t2) {
      return super.copy(t2), this.parameters = Object.assign({}, t2.parameters), this;
    }
    static fromJSON(t2) {
      return new _nu(t2.points, t2.segments, t2.phiStart, t2.phiLength);
    }
  };
  var iu = class _iu extends nu {
    constructor(t2 = 1, e = 1, n = 4, i = 8) {
      const r = new eu();
      r.absarc(0, -e / 2, t2, 1.5 * Math.PI, 0), r.absarc(0, e / 2, t2, 0, 0.5 * Math.PI), super(r.getPoints(n), i), this.type = "CapsuleGeometry", this.parameters = { radius: t2, length: e, capSegments: n, radialSegments: i };
    }
    static fromJSON(t2) {
      return new _iu(t2.radius, t2.length, t2.capSegments, t2.radialSegments);
    }
  };
  var ru = class _ru extends As {
    constructor(t2 = 1, e = 32, n = 0, i = 2 * Math.PI) {
      super(), this.type = "CircleGeometry", this.parameters = { radius: t2, segments: e, thetaStart: n, thetaLength: i }, e = Math.max(3, e);
      const r = [], s = [], a = [], o = [], l2 = new Ui(), c2 = new ti();
      s.push(0, 0, 0), a.push(0, 0, 1), o.push(0.5, 0.5);
      for (let r2 = 0, h2 = 3; r2 <= e; r2++, h2 += 3) {
        const u2 = n + r2 / e * i;
        l2.x = t2 * Math.cos(u2), l2.y = t2 * Math.sin(u2), s.push(l2.x, l2.y, l2.z), a.push(0, 0, 1), c2.x = (s[h2] / t2 + 1) / 2, c2.y = (s[h2 + 1] / t2 + 1) / 2, o.push(c2.x, c2.y);
      }
      for (let t3 = 1; t3 <= e; t3++) r.push(t3, t3 + 1, 0);
      this.setIndex(r), this.setAttribute("position", new vs(s, 3)), this.setAttribute("normal", new vs(a, 3)), this.setAttribute("uv", new vs(o, 2));
    }
    copy(t2) {
      return super.copy(t2), this.parameters = Object.assign({}, t2.parameters), this;
    }
    static fromJSON(t2) {
      return new _ru(t2.radius, t2.segments, t2.thetaStart, t2.thetaLength);
    }
  };
  var su = class _su extends As {
    constructor(t2 = 1, e = 1, n = 1, i = 32, r = 1, s = false, a = 0, o = 2 * Math.PI) {
      super(), this.type = "CylinderGeometry", this.parameters = { radiusTop: t2, radiusBottom: e, height: n, radialSegments: i, heightSegments: r, openEnded: s, thetaStart: a, thetaLength: o };
      const l2 = this;
      i = Math.floor(i), r = Math.floor(r);
      const c2 = [], h2 = [], u2 = [], d2 = [];
      let p2 = 0;
      const m = [], f = n / 2;
      let g = 0;
      function _(n2) {
        const r2 = p2, s2 = new ti(), m2 = new Ui();
        let _2 = 0;
        const v = true === n2 ? t2 : e, x = true === n2 ? 1 : -1;
        for (let t3 = 1; t3 <= i; t3++) h2.push(0, f * x, 0), u2.push(0, x, 0), d2.push(0.5, 0.5), p2++;
        const y = p2;
        for (let t3 = 0; t3 <= i; t3++) {
          const e2 = t3 / i * o + a, n3 = Math.cos(e2), r3 = Math.sin(e2);
          m2.x = v * r3, m2.y = f * x, m2.z = v * n3, h2.push(m2.x, m2.y, m2.z), u2.push(0, x, 0), s2.x = 0.5 * n3 + 0.5, s2.y = 0.5 * r3 * x + 0.5, d2.push(s2.x, s2.y), p2++;
        }
        for (let t3 = 0; t3 < i; t3++) {
          const e2 = r2 + t3, i2 = y + t3;
          true === n2 ? c2.push(i2, i2 + 1, e2) : c2.push(i2 + 1, i2, e2), _2 += 3;
        }
        l2.addGroup(g, _2, true === n2 ? 1 : 2), g += _2;
      }
      !function() {
        const s2 = new Ui(), _2 = new Ui();
        let v = 0;
        const x = (e - t2) / n;
        for (let l3 = 0; l3 <= r; l3++) {
          const c3 = [], g2 = l3 / r, v2 = g2 * (e - t2) + t2;
          for (let t3 = 0; t3 <= i; t3++) {
            const e2 = t3 / i, r2 = e2 * o + a, l4 = Math.sin(r2), m2 = Math.cos(r2);
            _2.x = v2 * l4, _2.y = -g2 * n + f, _2.z = v2 * m2, h2.push(_2.x, _2.y, _2.z), s2.set(l4, x, m2).normalize(), u2.push(s2.x, s2.y, s2.z), d2.push(e2, 1 - g2), c3.push(p2++);
          }
          m.push(c3);
        }
        for (let t3 = 0; t3 < i; t3++) for (let e2 = 0; e2 < r; e2++) {
          const n2 = m[e2][t3], i2 = m[e2 + 1][t3], r2 = m[e2 + 1][t3 + 1], s3 = m[e2][t3 + 1];
          c2.push(n2, i2, s3), c2.push(i2, r2, s3), v += 6;
        }
        l2.addGroup(g, v, 0), g += v;
      }(), false === s && (t2 > 0 && _(true), e > 0 && _(false)), this.setIndex(c2), this.setAttribute("position", new vs(h2, 3)), this.setAttribute("normal", new vs(u2, 3)), this.setAttribute("uv", new vs(d2, 2));
    }
    copy(t2) {
      return super.copy(t2), this.parameters = Object.assign({}, t2.parameters), this;
    }
    static fromJSON(t2) {
      return new _su(t2.radiusTop, t2.radiusBottom, t2.height, t2.radialSegments, t2.heightSegments, t2.openEnded, t2.thetaStart, t2.thetaLength);
    }
  };
  var au = class _au extends su {
    constructor(t2 = 1, e = 1, n = 32, i = 1, r = false, s = 0, a = 2 * Math.PI) {
      super(0, t2, e, n, i, r, s, a), this.type = "ConeGeometry", this.parameters = { radius: t2, height: e, radialSegments: n, heightSegments: i, openEnded: r, thetaStart: s, thetaLength: a };
    }
    static fromJSON(t2) {
      return new _au(t2.radius, t2.height, t2.radialSegments, t2.heightSegments, t2.openEnded, t2.thetaStart, t2.thetaLength);
    }
  };
  var ou = class _ou extends As {
    constructor(t2 = [], e = [], n = 1, i = 0) {
      super(), this.type = "PolyhedronGeometry", this.parameters = { vertices: t2, indices: e, radius: n, detail: i };
      const r = [], s = [];
      function a(t3, e2, n2, i2) {
        const r2 = i2 + 1, s2 = [];
        for (let i3 = 0; i3 <= r2; i3++) {
          s2[i3] = [];
          const a2 = t3.clone().lerp(n2, i3 / r2), o2 = e2.clone().lerp(n2, i3 / r2), l3 = r2 - i3;
          for (let t4 = 0; t4 <= l3; t4++) s2[i3][t4] = 0 === t4 && i3 === r2 ? a2 : a2.clone().lerp(o2, t4 / l3);
        }
        for (let t4 = 0; t4 < r2; t4++) for (let e3 = 0; e3 < 2 * (r2 - t4) - 1; e3++) {
          const n3 = Math.floor(e3 / 2);
          e3 % 2 == 0 ? (o(s2[t4][n3 + 1]), o(s2[t4 + 1][n3]), o(s2[t4][n3])) : (o(s2[t4][n3 + 1]), o(s2[t4 + 1][n3 + 1]), o(s2[t4 + 1][n3]));
        }
      }
      function o(t3) {
        r.push(t3.x, t3.y, t3.z);
      }
      function l2(e2, n2) {
        const i2 = 3 * e2;
        n2.x = t2[i2 + 0], n2.y = t2[i2 + 1], n2.z = t2[i2 + 2];
      }
      function c2(t3, e2, n2, i2) {
        i2 < 0 && 1 === t3.x && (s[e2] = t3.x - 1), 0 === n2.x && 0 === n2.z && (s[e2] = i2 / 2 / Math.PI + 0.5);
      }
      function h2(t3) {
        return Math.atan2(t3.z, -t3.x);
      }
      !function(t3) {
        const n2 = new Ui(), i2 = new Ui(), r2 = new Ui();
        for (let s2 = 0; s2 < e.length; s2 += 3) l2(e[s2 + 0], n2), l2(e[s2 + 1], i2), l2(e[s2 + 2], r2), a(n2, i2, r2, t3);
      }(i), function(t3) {
        const e2 = new Ui();
        for (let n2 = 0; n2 < r.length; n2 += 3) e2.x = r[n2 + 0], e2.y = r[n2 + 1], e2.z = r[n2 + 2], e2.normalize().multiplyScalar(t3), r[n2 + 0] = e2.x, r[n2 + 1] = e2.y, r[n2 + 2] = e2.z;
      }(n), function() {
        const t3 = new Ui();
        for (let n2 = 0; n2 < r.length; n2 += 3) {
          t3.x = r[n2 + 0], t3.y = r[n2 + 1], t3.z = r[n2 + 2];
          const i2 = h2(t3) / 2 / Math.PI + 0.5, a2 = (e2 = t3, Math.atan2(-e2.y, Math.sqrt(e2.x * e2.x + e2.z * e2.z)) / Math.PI + 0.5);
          s.push(i2, 1 - a2);
        }
        var e2;
        (function() {
          const t4 = new Ui(), e3 = new Ui(), n2 = new Ui(), i2 = new Ui(), a2 = new ti(), o2 = new ti(), l3 = new ti();
          for (let u2 = 0, d2 = 0; u2 < r.length; u2 += 9, d2 += 6) {
            t4.set(r[u2 + 0], r[u2 + 1], r[u2 + 2]), e3.set(r[u2 + 3], r[u2 + 4], r[u2 + 5]), n2.set(r[u2 + 6], r[u2 + 7], r[u2 + 8]), a2.set(s[d2 + 0], s[d2 + 1]), o2.set(s[d2 + 2], s[d2 + 3]), l3.set(s[d2 + 4], s[d2 + 5]), i2.copy(t4).add(e3).add(n2).divideScalar(3);
            const p2 = h2(i2);
            c2(a2, d2 + 0, t4, p2), c2(o2, d2 + 2, e3, p2), c2(l3, d2 + 4, n2, p2);
          }
        })(), function() {
          for (let t4 = 0; t4 < s.length; t4 += 6) {
            const e3 = s[t4 + 0], n2 = s[t4 + 2], i2 = s[t4 + 4], r2 = Math.max(e3, n2, i2), a2 = Math.min(e3, n2, i2);
            r2 > 0.9 && a2 < 0.1 && (e3 < 0.2 && (s[t4 + 0] += 1), n2 < 0.2 && (s[t4 + 2] += 1), i2 < 0.2 && (s[t4 + 4] += 1));
          }
        }();
      }(), this.setAttribute("position", new vs(r, 3)), this.setAttribute("normal", new vs(r.slice(), 3)), this.setAttribute("uv", new vs(s, 2)), 0 === i ? this.computeVertexNormals() : this.normalizeNormals();
    }
    copy(t2) {
      return super.copy(t2), this.parameters = Object.assign({}, t2.parameters), this;
    }
    static fromJSON(t2) {
      return new _ou(t2.vertices, t2.indices, t2.radius, t2.details);
    }
  };
  var lu = class _lu extends ou {
    constructor(t2 = 1, e = 0) {
      const n = (1 + Math.sqrt(5)) / 2, i = 1 / n;
      super([-1, -1, -1, -1, -1, 1, -1, 1, -1, -1, 1, 1, 1, -1, -1, 1, -1, 1, 1, 1, -1, 1, 1, 1, 0, -i, -n, 0, -i, n, 0, i, -n, 0, i, n, -i, -n, 0, -i, n, 0, i, -n, 0, i, n, 0, -n, 0, -i, n, 0, -i, -n, 0, i, n, 0, i], [3, 11, 7, 3, 7, 15, 3, 15, 13, 7, 19, 17, 7, 17, 6, 7, 6, 15, 17, 4, 8, 17, 8, 10, 17, 10, 6, 8, 0, 16, 8, 16, 2, 8, 2, 10, 0, 12, 1, 0, 1, 18, 0, 18, 16, 6, 10, 2, 6, 2, 13, 6, 13, 15, 2, 16, 18, 2, 18, 3, 2, 3, 13, 18, 1, 9, 18, 9, 11, 18, 11, 3, 4, 14, 12, 4, 12, 0, 4, 0, 8, 11, 9, 5, 11, 5, 19, 11, 19, 7, 19, 5, 14, 19, 14, 4, 19, 4, 17, 1, 12, 14, 1, 14, 5, 1, 5, 9], t2, e), this.type = "DodecahedronGeometry", this.parameters = { radius: t2, detail: e };
    }
    static fromJSON(t2) {
      return new _lu(t2.radius, t2.detail);
    }
  };
  var cu = new Ui();
  var hu = new Ui();
  var uu = new Ui();
  var du = new jr();
  var pu = class extends As {
    constructor(t2 = null, e = 1) {
      if (super(), this.type = "EdgesGeometry", this.parameters = { geometry: t2, thresholdAngle: e }, null !== t2) {
        const n = 4, i = Math.pow(10, n), r = Math.cos(Gn * e), s = t2.getIndex(), a = t2.getAttribute("position"), o = s ? s.count : a.count, l2 = [0, 0, 0], c2 = ["a", "b", "c"], h2 = new Array(3), u2 = {}, d2 = [];
        for (let t3 = 0; t3 < o; t3 += 3) {
          s ? (l2[0] = s.getX(t3), l2[1] = s.getX(t3 + 1), l2[2] = s.getX(t3 + 2)) : (l2[0] = t3, l2[1] = t3 + 1, l2[2] = t3 + 2);
          const { a: e2, b: n2, c: o2 } = du;
          if (e2.fromBufferAttribute(a, l2[0]), n2.fromBufferAttribute(a, l2[1]), o2.fromBufferAttribute(a, l2[2]), du.getNormal(uu), h2[0] = `${Math.round(e2.x * i)},${Math.round(e2.y * i)},${Math.round(e2.z * i)}`, h2[1] = `${Math.round(n2.x * i)},${Math.round(n2.y * i)},${Math.round(n2.z * i)}`, h2[2] = `${Math.round(o2.x * i)},${Math.round(o2.y * i)},${Math.round(o2.z * i)}`, h2[0] !== h2[1] && h2[1] !== h2[2] && h2[2] !== h2[0]) for (let t4 = 0; t4 < 3; t4++) {
            const e3 = (t4 + 1) % 3, n3 = h2[t4], i2 = h2[e3], s2 = du[c2[t4]], a2 = du[c2[e3]], o3 = `${n3}_${i2}`, p2 = `${i2}_${n3}`;
            p2 in u2 && u2[p2] ? (uu.dot(u2[p2].normal) <= r && (d2.push(s2.x, s2.y, s2.z), d2.push(a2.x, a2.y, a2.z)), u2[p2] = null) : o3 in u2 || (u2[o3] = { index0: l2[t4], index1: l2[e3], normal: uu.clone() });
          }
        }
        for (const t3 in u2) if (u2[t3]) {
          const { index0: e2, index1: n2 } = u2[t3];
          cu.fromBufferAttribute(a, e2), hu.fromBufferAttribute(a, n2), d2.push(cu.x, cu.y, cu.z), d2.push(hu.x, hu.y, hu.z);
        }
        this.setAttribute("position", new vs(d2, 3));
      }
    }
    copy(t2) {
      return super.copy(t2), this.parameters = Object.assign({}, t2.parameters), this;
    }
  };
  var mu = class extends eu {
    constructor(t2) {
      super(t2), this.uuid = Xn(), this.type = "Shape", this.holes = [];
    }
    getPointsHoles(t2) {
      const e = [];
      for (let n = 0, i = this.holes.length; n < i; n++) e[n] = this.holes[n].getPoints(t2);
      return e;
    }
    extractPoints(t2) {
      return { shape: this.getPoints(t2), holes: this.getPointsHoles(t2) };
    }
    copy(t2) {
      super.copy(t2), this.holes = [];
      for (let e = 0, n = t2.holes.length; e < n; e++) {
        const n2 = t2.holes[e];
        this.holes.push(n2.clone());
      }
      return this;
    }
    toJSON() {
      const t2 = super.toJSON();
      t2.uuid = this.uuid, t2.holes = [];
      for (let e = 0, n = this.holes.length; e < n; e++) {
        const n2 = this.holes[e];
        t2.holes.push(n2.toJSON());
      }
      return t2;
    }
    fromJSON(t2) {
      super.fromJSON(t2), this.uuid = t2.uuid, this.holes = [];
      for (let e = 0, n = t2.holes.length; e < n; e++) {
        const n2 = t2.holes[e];
        this.holes.push(new eu().fromJSON(n2));
      }
      return this;
    }
  };
  var fu = function(t2, e, n = 2) {
    const i = e && e.length, r = i ? e[0] * n : t2.length;
    let s = gu(t2, 0, r, n, true);
    const a = [];
    if (!s || s.next === s.prev) return a;
    let o, l2, c2, h2, u2, d2, p2;
    if (i && (s = function(t3, e2, n2, i2) {
      const r2 = [];
      let s2, a2, o2, l3, c3;
      for (s2 = 0, a2 = e2.length; s2 < a2; s2++) o2 = e2[s2] * i2, l3 = s2 < a2 - 1 ? e2[s2 + 1] * i2 : t3.length, c3 = gu(t3, o2, l3, i2, false), c3 === c3.next && (c3.steiner = true), r2.push(Au(c3));
      for (r2.sort(bu), s2 = 0; s2 < r2.length; s2++) n2 = Eu(r2[s2], n2);
      return n2;
    }(t2, e, s, n)), t2.length > 80 * n) {
      o = c2 = t2[0], l2 = h2 = t2[1];
      for (let e2 = n; e2 < r; e2 += n) u2 = t2[e2], d2 = t2[e2 + 1], u2 < o && (o = u2), d2 < l2 && (l2 = d2), u2 > c2 && (c2 = u2), d2 > h2 && (h2 = d2);
      p2 = Math.max(c2 - o, h2 - l2), p2 = 0 !== p2 ? 32767 / p2 : 0;
    }
    return vu(s, a, n, o, l2, p2, 0), a;
  };
  function gu(t2, e, n, i, r) {
    let s, a;
    if (r === function(t3, e2, n2, i2) {
      let r2 = 0;
      for (let s2 = e2, a2 = n2 - i2; s2 < n2; s2 += i2) r2 += (t3[a2] - t3[s2]) * (t3[s2 + 1] + t3[a2 + 1]), a2 = s2;
      return r2;
    }(t2, e, n, i) > 0) for (s = e; s < n; s += i) a = Fu(s, t2[s], t2[s + 1], a);
    else for (s = n - i; s >= e; s -= i) a = Fu(s, t2[s], t2[s + 1], a);
    return a && Lu(a, a.next) && (Bu(a), a = a.next), a;
  }
  function _u(t2, e) {
    if (!t2) return t2;
    e || (e = t2);
    let n, i = t2;
    do {
      if (n = false, i.steiner || !Lu(i, i.next) && 0 !== Pu(i.prev, i, i.next)) i = i.next;
      else {
        if (Bu(i), i = e = i.prev, i === i.next) break;
        n = true;
      }
    } while (n || i !== e);
    return e;
  }
  function vu(t2, e, n, i, r, s, a) {
    if (!t2) return;
    !a && s && function(t3, e2, n2, i2) {
      let r2 = t3;
      do {
        0 === r2.z && (r2.z = wu(r2.x, r2.y, e2, n2, i2)), r2.prevZ = r2.prev, r2.nextZ = r2.next, r2 = r2.next;
      } while (r2 !== t3);
      r2.prevZ.nextZ = null, r2.prevZ = null, function(t4) {
        let e3, n3, i3, r3, s2, a2, o2, l3, c3 = 1;
        do {
          for (n3 = t4, t4 = null, s2 = null, a2 = 0; n3; ) {
            for (a2++, i3 = n3, o2 = 0, e3 = 0; e3 < c3 && (o2++, i3 = i3.nextZ, i3); e3++) ;
            for (l3 = c3; o2 > 0 || l3 > 0 && i3; ) 0 !== o2 && (0 === l3 || !i3 || n3.z <= i3.z) ? (r3 = n3, n3 = n3.nextZ, o2--) : (r3 = i3, i3 = i3.nextZ, l3--), s2 ? s2.nextZ = r3 : t4 = r3, r3.prevZ = s2, s2 = r3;
            n3 = i3;
          }
          s2.nextZ = null, c3 *= 2;
        } while (a2 > 1);
      }(r2);
    }(t2, i, r, s);
    let o, l2, c2 = t2;
    for (; t2.prev !== t2.next; ) if (o = t2.prev, l2 = t2.next, s ? yu(t2, i, r, s) : xu(t2)) e.push(o.i / n | 0), e.push(t2.i / n | 0), e.push(l2.i / n | 0), Bu(t2), t2 = l2.next, c2 = l2.next;
    else if ((t2 = l2) === c2) {
      a ? 1 === a ? vu(t2 = Mu(_u(t2), e, n), e, n, i, r, s, 2) : 2 === a && Su(t2, e, n, i, r, s) : vu(_u(t2), e, n, i, r, s, 1);
      break;
    }
  }
  function xu(t2) {
    const e = t2.prev, n = t2, i = t2.next;
    if (Pu(e, n, i) >= 0) return false;
    const r = e.x, s = n.x, a = i.x, o = e.y, l2 = n.y, c2 = i.y, h2 = r < s ? r < a ? r : a : s < a ? s : a, u2 = o < l2 ? o < c2 ? o : c2 : l2 < c2 ? l2 : c2, d2 = r > s ? r > a ? r : a : s > a ? s : a, p2 = o > l2 ? o > c2 ? o : c2 : l2 > c2 ? l2 : c2;
    let m = i.next;
    for (; m !== e; ) {
      if (m.x >= h2 && m.x <= d2 && m.y >= u2 && m.y <= p2 && Ru(r, o, s, l2, a, c2, m.x, m.y) && Pu(m.prev, m, m.next) >= 0) return false;
      m = m.next;
    }
    return true;
  }
  function yu(t2, e, n, i) {
    const r = t2.prev, s = t2, a = t2.next;
    if (Pu(r, s, a) >= 0) return false;
    const o = r.x, l2 = s.x, c2 = a.x, h2 = r.y, u2 = s.y, d2 = a.y, p2 = o < l2 ? o < c2 ? o : c2 : l2 < c2 ? l2 : c2, m = h2 < u2 ? h2 < d2 ? h2 : d2 : u2 < d2 ? u2 : d2, f = o > l2 ? o > c2 ? o : c2 : l2 > c2 ? l2 : c2, g = h2 > u2 ? h2 > d2 ? h2 : d2 : u2 > d2 ? u2 : d2, _ = wu(p2, m, e, n, i), v = wu(f, g, e, n, i);
    let x = t2.prevZ, y = t2.nextZ;
    for (; x && x.z >= _ && y && y.z <= v; ) {
      if (x.x >= p2 && x.x <= f && x.y >= m && x.y <= g && x !== r && x !== a && Ru(o, h2, l2, u2, c2, d2, x.x, x.y) && Pu(x.prev, x, x.next) >= 0) return false;
      if (x = x.prevZ, y.x >= p2 && y.x <= f && y.y >= m && y.y <= g && y !== r && y !== a && Ru(o, h2, l2, u2, c2, d2, y.x, y.y) && Pu(y.prev, y, y.next) >= 0) return false;
      y = y.nextZ;
    }
    for (; x && x.z >= _; ) {
      if (x.x >= p2 && x.x <= f && x.y >= m && x.y <= g && x !== r && x !== a && Ru(o, h2, l2, u2, c2, d2, x.x, x.y) && Pu(x.prev, x, x.next) >= 0) return false;
      x = x.prevZ;
    }
    for (; y && y.z <= v; ) {
      if (y.x >= p2 && y.x <= f && y.y >= m && y.y <= g && y !== r && y !== a && Ru(o, h2, l2, u2, c2, d2, y.x, y.y) && Pu(y.prev, y, y.next) >= 0) return false;
      y = y.nextZ;
    }
    return true;
  }
  function Mu(t2, e, n) {
    let i = t2;
    do {
      const r = i.prev, s = i.next.next;
      !Lu(r, s) && Iu(r, i, i.next, s) && Du(r, s) && Du(s, r) && (e.push(r.i / n | 0), e.push(i.i / n | 0), e.push(s.i / n | 0), Bu(i), Bu(i.next), i = t2 = s), i = i.next;
    } while (i !== t2);
    return _u(i);
  }
  function Su(t2, e, n, i, r, s) {
    let a = t2;
    do {
      let t3 = a.next.next;
      for (; t3 !== a.prev; ) {
        if (a.i !== t3.i && Cu(a, t3)) {
          let o = Ou(a, t3);
          return a = _u(a, a.next), o = _u(o, o.next), vu(a, e, n, i, r, s, 0), void vu(o, e, n, i, r, s, 0);
        }
        t3 = t3.next;
      }
      a = a.next;
    } while (a !== t2);
  }
  function bu(t2, e) {
    return t2.x - e.x;
  }
  function Eu(t2, e) {
    const n = function(t3, e2) {
      let n2, i2 = e2, r = -1 / 0;
      const s = t3.x, a = t3.y;
      do {
        if (a <= i2.y && a >= i2.next.y && i2.next.y !== i2.y) {
          const t4 = i2.x + (a - i2.y) * (i2.next.x - i2.x) / (i2.next.y - i2.y);
          if (t4 <= s && t4 > r && (r = t4, n2 = i2.x < i2.next.x ? i2 : i2.next, t4 === s)) return n2;
        }
        i2 = i2.next;
      } while (i2 !== e2);
      if (!n2) return null;
      const o = n2, l2 = n2.x, c2 = n2.y;
      let h2, u2 = 1 / 0;
      i2 = n2;
      do {
        s >= i2.x && i2.x >= l2 && s !== i2.x && Ru(a < c2 ? s : r, a, l2, c2, a < c2 ? r : s, a, i2.x, i2.y) && (h2 = Math.abs(a - i2.y) / (s - i2.x), Du(i2, t3) && (h2 < u2 || h2 === u2 && (i2.x > n2.x || i2.x === n2.x && Tu(n2, i2))) && (n2 = i2, u2 = h2)), i2 = i2.next;
      } while (i2 !== o);
      return n2;
    }(t2, e);
    if (!n) return e;
    const i = Ou(n, t2);
    return _u(i, i.next), _u(n, n.next);
  }
  function Tu(t2, e) {
    return Pu(t2.prev, t2, e.prev) < 0 && Pu(e.next, t2, t2.next) < 0;
  }
  function wu(t2, e, n, i, r) {
    return (t2 = 1431655765 & ((t2 = 858993459 & ((t2 = 252645135 & ((t2 = 16711935 & ((t2 = (t2 - n) * r | 0) | t2 << 8)) | t2 << 4)) | t2 << 2)) | t2 << 1)) | (e = 1431655765 & ((e = 858993459 & ((e = 252645135 & ((e = 16711935 & ((e = (e - i) * r | 0) | e << 8)) | e << 4)) | e << 2)) | e << 1)) << 1;
  }
  function Au(t2) {
    let e = t2, n = t2;
    do {
      (e.x < n.x || e.x === n.x && e.y < n.y) && (n = e), e = e.next;
    } while (e !== t2);
    return n;
  }
  function Ru(t2, e, n, i, r, s, a, o) {
    return (r - a) * (e - o) >= (t2 - a) * (s - o) && (t2 - a) * (i - o) >= (n - a) * (e - o) && (n - a) * (s - o) >= (r - a) * (i - o);
  }
  function Cu(t2, e) {
    return t2.next.i !== e.i && t2.prev.i !== e.i && !function(t3, e2) {
      let n = t3;
      do {
        if (n.i !== t3.i && n.next.i !== t3.i && n.i !== e2.i && n.next.i !== e2.i && Iu(n, n.next, t3, e2)) return true;
        n = n.next;
      } while (n !== t3);
      return false;
    }(t2, e) && (Du(t2, e) && Du(e, t2) && function(t3, e2) {
      let n = t3, i = false;
      const r = (t3.x + e2.x) / 2, s = (t3.y + e2.y) / 2;
      do {
        n.y > s != n.next.y > s && n.next.y !== n.y && r < (n.next.x - n.x) * (s - n.y) / (n.next.y - n.y) + n.x && (i = !i), n = n.next;
      } while (n !== t3);
      return i;
    }(t2, e) && (Pu(t2.prev, t2, e.prev) || Pu(t2, e.prev, e)) || Lu(t2, e) && Pu(t2.prev, t2, t2.next) > 0 && Pu(e.prev, e, e.next) > 0);
  }
  function Pu(t2, e, n) {
    return (e.y - t2.y) * (n.x - e.x) - (e.x - t2.x) * (n.y - e.y);
  }
  function Lu(t2, e) {
    return t2.x === e.x && t2.y === e.y;
  }
  function Iu(t2, e, n, i) {
    const r = Nu(Pu(t2, e, n)), s = Nu(Pu(t2, e, i)), a = Nu(Pu(n, i, t2)), o = Nu(Pu(n, i, e));
    return r !== s && a !== o || (!(0 !== r || !Uu(t2, n, e)) || (!(0 !== s || !Uu(t2, i, e)) || (!(0 !== a || !Uu(n, t2, i)) || !(0 !== o || !Uu(n, e, i)))));
  }
  function Uu(t2, e, n) {
    return e.x <= Math.max(t2.x, n.x) && e.x >= Math.min(t2.x, n.x) && e.y <= Math.max(t2.y, n.y) && e.y >= Math.min(t2.y, n.y);
  }
  function Nu(t2) {
    return t2 > 0 ? 1 : t2 < 0 ? -1 : 0;
  }
  function Du(t2, e) {
    return Pu(t2.prev, t2, t2.next) < 0 ? Pu(t2, e, t2.next) >= 0 && Pu(t2, t2.prev, e) >= 0 : Pu(t2, e, t2.prev) < 0 || Pu(t2, t2.next, e) < 0;
  }
  function Ou(t2, e) {
    const n = new zu(t2.i, t2.x, t2.y), i = new zu(e.i, e.x, e.y), r = t2.next, s = e.prev;
    return t2.next = e, e.prev = t2, n.next = r, r.prev = n, i.next = n, n.prev = i, s.next = i, i.prev = s, i;
  }
  function Fu(t2, e, n, i) {
    const r = new zu(t2, e, n);
    return i ? (r.next = i.next, r.prev = i, i.next.prev = r, i.next = r) : (r.prev = r, r.next = r), r;
  }
  function Bu(t2) {
    t2.next.prev = t2.prev, t2.prev.next = t2.next, t2.prevZ && (t2.prevZ.nextZ = t2.nextZ), t2.nextZ && (t2.nextZ.prevZ = t2.prevZ);
  }
  function zu(t2, e, n) {
    this.i = t2, this.x = e, this.y = n, this.prev = null, this.next = null, this.z = 0, this.prevZ = null, this.nextZ = null, this.steiner = false;
  }
  var Hu = class _Hu {
    static area(t2) {
      const e = t2.length;
      let n = 0;
      for (let i = e - 1, r = 0; r < e; i = r++) n += t2[i].x * t2[r].y - t2[r].x * t2[i].y;
      return 0.5 * n;
    }
    static isClockWise(t2) {
      return _Hu.area(t2) < 0;
    }
    static triangulateShape(t2, e) {
      const n = [], i = [], r = [];
      Vu(t2), ku(n, t2);
      let s = t2.length;
      e.forEach(Vu);
      for (let t3 = 0; t3 < e.length; t3++) i.push(s), s += e[t3].length, ku(n, e[t3]);
      const a = fu(n, i);
      for (let t3 = 0; t3 < a.length; t3 += 3) r.push(a.slice(t3, t3 + 3));
      return r;
    }
  };
  function Vu(t2) {
    const e = t2.length;
    e > 2 && t2[e - 1].equals(t2[0]) && t2.pop();
  }
  function ku(t2, e) {
    for (let n = 0; n < e.length; n++) t2.push(e[n].x), t2.push(e[n].y);
  }
  var Gu = class _Gu extends As {
    constructor(t2 = new mu([new ti(0.5, 0.5), new ti(-0.5, 0.5), new ti(-0.5, -0.5), new ti(0.5, -0.5)]), e = {}) {
      super(), this.type = "ExtrudeGeometry", this.parameters = { shapes: t2, options: e }, t2 = Array.isArray(t2) ? t2 : [t2];
      const n = this, i = [], r = [];
      for (let e2 = 0, n2 = t2.length; e2 < n2; e2++) {
        s(t2[e2]);
      }
      function s(t3) {
        const s2 = [], a = void 0 !== e.curveSegments ? e.curveSegments : 12, o = void 0 !== e.steps ? e.steps : 1, l2 = void 0 !== e.depth ? e.depth : 1;
        let c2 = void 0 === e.bevelEnabled || e.bevelEnabled, h2 = void 0 !== e.bevelThickness ? e.bevelThickness : 0.2, u2 = void 0 !== e.bevelSize ? e.bevelSize : h2 - 0.1, d2 = void 0 !== e.bevelOffset ? e.bevelOffset : 0, p2 = void 0 !== e.bevelSegments ? e.bevelSegments : 3;
        const m = e.extrudePath, f = void 0 !== e.UVGenerator ? e.UVGenerator : Wu;
        let g, _, v, x, y, M2 = false;
        m && (g = m.getSpacedPoints(o), M2 = true, c2 = false, _ = m.computeFrenetFrames(o, false), v = new Ui(), x = new Ui(), y = new Ui()), c2 || (p2 = 0, h2 = 0, u2 = 0, d2 = 0);
        const S = t3.extractPoints(a);
        let b = S.shape;
        const E = S.holes;
        if (!Hu.isClockWise(b)) {
          b = b.reverse();
          for (let t4 = 0, e2 = E.length; t4 < e2; t4++) {
            const e3 = E[t4];
            Hu.isClockWise(e3) && (E[t4] = e3.reverse());
          }
        }
        const T = Hu.triangulateShape(b, E), w = b;
        for (let t4 = 0, e2 = E.length; t4 < e2; t4++) {
          const e3 = E[t4];
          b = b.concat(e3);
        }
        function A(t4, e2, n2) {
          return e2 || console.error("THREE.ExtrudeGeometry: vec does not exist"), t4.clone().addScaledVector(e2, n2);
        }
        const R = b.length, C = T.length;
        function P2(t4, e2, n2) {
          let i2, r2, s3;
          const a2 = t4.x - e2.x, o2 = t4.y - e2.y, l3 = n2.x - t4.x, c3 = n2.y - t4.y, h3 = a2 * a2 + o2 * o2, u3 = a2 * c3 - o2 * l3;
          if (Math.abs(u3) > Number.EPSILON) {
            const u4 = Math.sqrt(h3), d3 = Math.sqrt(l3 * l3 + c3 * c3), p3 = e2.x - o2 / u4, m2 = e2.y + a2 / u4, f2 = ((n2.x - c3 / d3 - p3) * c3 - (n2.y + l3 / d3 - m2) * l3) / (a2 * c3 - o2 * l3);
            i2 = p3 + a2 * f2 - t4.x, r2 = m2 + o2 * f2 - t4.y;
            const g2 = i2 * i2 + r2 * r2;
            if (g2 <= 2) return new ti(i2, r2);
            s3 = Math.sqrt(g2 / 2);
          } else {
            let t5 = false;
            a2 > Number.EPSILON ? l3 > Number.EPSILON && (t5 = true) : a2 < -Number.EPSILON ? l3 < -Number.EPSILON && (t5 = true) : Math.sign(o2) === Math.sign(c3) && (t5 = true), t5 ? (i2 = -o2, r2 = a2, s3 = Math.sqrt(h3)) : (i2 = a2, r2 = o2, s3 = Math.sqrt(h3 / 2));
          }
          return new ti(i2 / s3, r2 / s3);
        }
        const L2 = [];
        for (let t4 = 0, e2 = w.length, n2 = e2 - 1, i2 = t4 + 1; t4 < e2; t4++, n2++, i2++) n2 === e2 && (n2 = 0), i2 === e2 && (i2 = 0), L2[t4] = P2(w[t4], w[n2], w[i2]);
        const I = [];
        let U, N = L2.concat();
        for (let t4 = 0, e2 = E.length; t4 < e2; t4++) {
          const e3 = E[t4];
          U = [];
          for (let t5 = 0, n2 = e3.length, i2 = n2 - 1, r2 = t5 + 1; t5 < n2; t5++, i2++, r2++) i2 === n2 && (i2 = 0), r2 === n2 && (r2 = 0), U[t5] = P2(e3[t5], e3[i2], e3[r2]);
          I.push(U), N = N.concat(U);
        }
        for (let t4 = 0; t4 < p2; t4++) {
          const e2 = t4 / p2, n2 = h2 * Math.cos(e2 * Math.PI / 2), i2 = u2 * Math.sin(e2 * Math.PI / 2) + d2;
          for (let t5 = 0, e3 = w.length; t5 < e3; t5++) {
            const e4 = A(w[t5], L2[t5], i2);
            F(e4.x, e4.y, -n2);
          }
          for (let t5 = 0, e3 = E.length; t5 < e3; t5++) {
            const e4 = E[t5];
            U = I[t5];
            for (let t6 = 0, r2 = e4.length; t6 < r2; t6++) {
              const r3 = A(e4[t6], U[t6], i2);
              F(r3.x, r3.y, -n2);
            }
          }
        }
        const D = u2 + d2;
        for (let t4 = 0; t4 < R; t4++) {
          const e2 = c2 ? A(b[t4], N[t4], D) : b[t4];
          M2 ? (x.copy(_.normals[0]).multiplyScalar(e2.x), v.copy(_.binormals[0]).multiplyScalar(e2.y), y.copy(g[0]).add(x).add(v), F(y.x, y.y, y.z)) : F(e2.x, e2.y, 0);
        }
        for (let t4 = 1; t4 <= o; t4++) for (let e2 = 0; e2 < R; e2++) {
          const n2 = c2 ? A(b[e2], N[e2], D) : b[e2];
          M2 ? (x.copy(_.normals[t4]).multiplyScalar(n2.x), v.copy(_.binormals[t4]).multiplyScalar(n2.y), y.copy(g[t4]).add(x).add(v), F(y.x, y.y, y.z)) : F(n2.x, n2.y, l2 / o * t4);
        }
        for (let t4 = p2 - 1; t4 >= 0; t4--) {
          const e2 = t4 / p2, n2 = h2 * Math.cos(e2 * Math.PI / 2), i2 = u2 * Math.sin(e2 * Math.PI / 2) + d2;
          for (let t5 = 0, e3 = w.length; t5 < e3; t5++) {
            const e4 = A(w[t5], L2[t5], i2);
            F(e4.x, e4.y, l2 + n2);
          }
          for (let t5 = 0, e3 = E.length; t5 < e3; t5++) {
            const e4 = E[t5];
            U = I[t5];
            for (let t6 = 0, r2 = e4.length; t6 < r2; t6++) {
              const r3 = A(e4[t6], U[t6], i2);
              M2 ? F(r3.x, r3.y + g[o - 1].y, g[o - 1].x + n2) : F(r3.x, r3.y, l2 + n2);
            }
          }
        }
        function O(t4, e2) {
          let n2 = t4.length;
          for (; --n2 >= 0; ) {
            const i2 = n2;
            let r2 = n2 - 1;
            r2 < 0 && (r2 = t4.length - 1);
            for (let t5 = 0, n3 = o + 2 * p2; t5 < n3; t5++) {
              const n4 = R * t5, s3 = R * (t5 + 1);
              z(e2 + i2 + n4, e2 + r2 + n4, e2 + r2 + s3, e2 + i2 + s3);
            }
          }
        }
        function F(t4, e2, n2) {
          s2.push(t4), s2.push(e2), s2.push(n2);
        }
        function B(t4, e2, r2) {
          H(t4), H(e2), H(r2);
          const s3 = i.length / 3, a2 = f.generateTopUV(n, i, s3 - 3, s3 - 2, s3 - 1);
          V(a2[0]), V(a2[1]), V(a2[2]);
        }
        function z(t4, e2, r2, s3) {
          H(t4), H(e2), H(s3), H(e2), H(r2), H(s3);
          const a2 = i.length / 3, o2 = f.generateSideWallUV(n, i, a2 - 6, a2 - 3, a2 - 2, a2 - 1);
          V(o2[0]), V(o2[1]), V(o2[3]), V(o2[1]), V(o2[2]), V(o2[3]);
        }
        function H(t4) {
          i.push(s2[3 * t4 + 0]), i.push(s2[3 * t4 + 1]), i.push(s2[3 * t4 + 2]);
        }
        function V(t4) {
          r.push(t4.x), r.push(t4.y);
        }
        !function() {
          const t4 = i.length / 3;
          if (c2) {
            let t5 = 0, e2 = R * t5;
            for (let t6 = 0; t6 < C; t6++) {
              const n2 = T[t6];
              B(n2[2] + e2, n2[1] + e2, n2[0] + e2);
            }
            t5 = o + 2 * p2, e2 = R * t5;
            for (let t6 = 0; t6 < C; t6++) {
              const n2 = T[t6];
              B(n2[0] + e2, n2[1] + e2, n2[2] + e2);
            }
          } else {
            for (let t5 = 0; t5 < C; t5++) {
              const e2 = T[t5];
              B(e2[2], e2[1], e2[0]);
            }
            for (let t5 = 0; t5 < C; t5++) {
              const e2 = T[t5];
              B(e2[0] + R * o, e2[1] + R * o, e2[2] + R * o);
            }
          }
          n.addGroup(t4, i.length / 3 - t4, 0);
        }(), function() {
          const t4 = i.length / 3;
          let e2 = 0;
          O(w, e2), e2 += w.length;
          for (let t5 = 0, n2 = E.length; t5 < n2; t5++) {
            const n3 = E[t5];
            O(n3, e2), e2 += n3.length;
          }
          n.addGroup(t4, i.length / 3 - t4, 1);
        }();
      }
      this.setAttribute("position", new vs(i, 3)), this.setAttribute("uv", new vs(r, 2)), this.computeVertexNormals();
    }
    copy(t2) {
      return super.copy(t2), this.parameters = Object.assign({}, t2.parameters), this;
    }
    toJSON() {
      const t2 = super.toJSON();
      return function(t3, e, n) {
        if (n.shapes = [], Array.isArray(t3)) for (let e2 = 0, i = t3.length; e2 < i; e2++) {
          const i2 = t3[e2];
          n.shapes.push(i2.uuid);
        }
        else n.shapes.push(t3.uuid);
        n.options = Object.assign({}, e), void 0 !== e.extrudePath && (n.options.extrudePath = e.extrudePath.toJSON());
        return n;
      }(this.parameters.shapes, this.parameters.options, t2);
    }
    static fromJSON(t2, e) {
      const n = [];
      for (let i2 = 0, r = t2.shapes.length; i2 < r; i2++) {
        const r2 = e[t2.shapes[i2]];
        n.push(r2);
      }
      const i = t2.options.extrudePath;
      return void 0 !== i && (t2.options.extrudePath = new Qh[i.type]().fromJSON(i)), new _Gu(n, t2.options);
    }
  };
  var Wu = { generateTopUV: function(t2, e, n, i, r) {
    const s = e[3 * n], a = e[3 * n + 1], o = e[3 * i], l2 = e[3 * i + 1], c2 = e[3 * r], h2 = e[3 * r + 1];
    return [new ti(s, a), new ti(o, l2), new ti(c2, h2)];
  }, generateSideWallUV: function(t2, e, n, i, r, s) {
    const a = e[3 * n], o = e[3 * n + 1], l2 = e[3 * n + 2], c2 = e[3 * i], h2 = e[3 * i + 1], u2 = e[3 * i + 2], d2 = e[3 * r], p2 = e[3 * r + 1], m = e[3 * r + 2], f = e[3 * s], g = e[3 * s + 1], _ = e[3 * s + 2];
    return Math.abs(o - h2) < Math.abs(a - c2) ? [new ti(a, 1 - l2), new ti(c2, 1 - u2), new ti(d2, 1 - m), new ti(f, 1 - _)] : [new ti(o, 1 - l2), new ti(h2, 1 - u2), new ti(p2, 1 - m), new ti(g, 1 - _)];
  } };
  var Xu = class _Xu extends ou {
    constructor(t2 = 1, e = 0) {
      const n = (1 + Math.sqrt(5)) / 2;
      super([-1, n, 0, 1, n, 0, -1, -n, 0, 1, -n, 0, 0, -1, n, 0, 1, n, 0, -1, -n, 0, 1, -n, n, 0, -1, n, 0, 1, -n, 0, -1, -n, 0, 1], [0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8, 3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1], t2, e), this.type = "IcosahedronGeometry", this.parameters = { radius: t2, detail: e };
    }
    static fromJSON(t2) {
      return new _Xu(t2.radius, t2.detail);
    }
  };
  var ju = class _ju extends ou {
    constructor(t2 = 1, e = 0) {
      super([1, 0, 0, -1, 0, 0, 0, 1, 0, 0, -1, 0, 0, 0, 1, 0, 0, -1], [0, 2, 4, 0, 4, 3, 0, 3, 5, 0, 5, 2, 1, 2, 5, 1, 5, 3, 1, 3, 4, 1, 4, 2], t2, e), this.type = "OctahedronGeometry", this.parameters = { radius: t2, detail: e };
    }
    static fromJSON(t2) {
      return new _ju(t2.radius, t2.detail);
    }
  };
  var qu = class _qu extends As {
    constructor(t2 = 0.5, e = 1, n = 32, i = 1, r = 0, s = 2 * Math.PI) {
      super(), this.type = "RingGeometry", this.parameters = { innerRadius: t2, outerRadius: e, thetaSegments: n, phiSegments: i, thetaStart: r, thetaLength: s }, n = Math.max(3, n);
      const a = [], o = [], l2 = [], c2 = [];
      let h2 = t2;
      const u2 = (e - t2) / (i = Math.max(1, i)), d2 = new Ui(), p2 = new ti();
      for (let t3 = 0; t3 <= i; t3++) {
        for (let t4 = 0; t4 <= n; t4++) {
          const i2 = r + t4 / n * s;
          d2.x = h2 * Math.cos(i2), d2.y = h2 * Math.sin(i2), o.push(d2.x, d2.y, d2.z), l2.push(0, 0, 1), p2.x = (d2.x / e + 1) / 2, p2.y = (d2.y / e + 1) / 2, c2.push(p2.x, p2.y);
        }
        h2 += u2;
      }
      for (let t3 = 0; t3 < i; t3++) {
        const e2 = t3 * (n + 1);
        for (let t4 = 0; t4 < n; t4++) {
          const i2 = t4 + e2, r2 = i2, s2 = i2 + n + 1, o2 = i2 + n + 2, l3 = i2 + 1;
          a.push(r2, s2, l3), a.push(s2, o2, l3);
        }
      }
      this.setIndex(a), this.setAttribute("position", new vs(o, 3)), this.setAttribute("normal", new vs(l2, 3)), this.setAttribute("uv", new vs(c2, 2));
    }
    copy(t2) {
      return super.copy(t2), this.parameters = Object.assign({}, t2.parameters), this;
    }
    static fromJSON(t2) {
      return new _qu(t2.innerRadius, t2.outerRadius, t2.thetaSegments, t2.phiSegments, t2.thetaStart, t2.thetaLength);
    }
  };
  var Yu = class _Yu extends As {
    constructor(t2 = new mu([new ti(0, 0.5), new ti(-0.5, -0.5), new ti(0.5, -0.5)]), e = 12) {
      super(), this.type = "ShapeGeometry", this.parameters = { shapes: t2, curveSegments: e };
      const n = [], i = [], r = [], s = [];
      let a = 0, o = 0;
      if (false === Array.isArray(t2)) l2(t2);
      else for (let e2 = 0; e2 < t2.length; e2++) l2(t2[e2]), this.addGroup(a, o, e2), a += o, o = 0;
      function l2(t3) {
        const a2 = i.length / 3, l3 = t3.extractPoints(e);
        let c2 = l3.shape;
        const h2 = l3.holes;
        false === Hu.isClockWise(c2) && (c2 = c2.reverse());
        for (let t4 = 0, e2 = h2.length; t4 < e2; t4++) {
          const e3 = h2[t4];
          true === Hu.isClockWise(e3) && (h2[t4] = e3.reverse());
        }
        const u2 = Hu.triangulateShape(c2, h2);
        for (let t4 = 0, e2 = h2.length; t4 < e2; t4++) {
          const e3 = h2[t4];
          c2 = c2.concat(e3);
        }
        for (let t4 = 0, e2 = c2.length; t4 < e2; t4++) {
          const e3 = c2[t4];
          i.push(e3.x, e3.y, 0), r.push(0, 0, 1), s.push(e3.x, e3.y);
        }
        for (let t4 = 0, e2 = u2.length; t4 < e2; t4++) {
          const e3 = u2[t4], i2 = e3[0] + a2, r2 = e3[1] + a2, s2 = e3[2] + a2;
          n.push(i2, r2, s2), o += 3;
        }
      }
      this.setIndex(n), this.setAttribute("position", new vs(i, 3)), this.setAttribute("normal", new vs(r, 3)), this.setAttribute("uv", new vs(s, 2));
    }
    copy(t2) {
      return super.copy(t2), this.parameters = Object.assign({}, t2.parameters), this;
    }
    toJSON() {
      const t2 = super.toJSON();
      return function(t3, e) {
        if (e.shapes = [], Array.isArray(t3)) for (let n = 0, i = t3.length; n < i; n++) {
          const i2 = t3[n];
          e.shapes.push(i2.uuid);
        }
        else e.shapes.push(t3.uuid);
        return e;
      }(this.parameters.shapes, t2);
    }
    static fromJSON(t2, e) {
      const n = [];
      for (let i = 0, r = t2.shapes.length; i < r; i++) {
        const r2 = e[t2.shapes[i]];
        n.push(r2);
      }
      return new _Yu(n, t2.curveSegments);
    }
  };
  var Zu = class _Zu extends As {
    constructor(t2 = 1, e = 32, n = 16, i = 0, r = 2 * Math.PI, s = 0, a = Math.PI) {
      super(), this.type = "SphereGeometry", this.parameters = { radius: t2, widthSegments: e, heightSegments: n, phiStart: i, phiLength: r, thetaStart: s, thetaLength: a }, e = Math.max(3, Math.floor(e)), n = Math.max(2, Math.floor(n));
      const o = Math.min(s + a, Math.PI);
      let l2 = 0;
      const c2 = [], h2 = new Ui(), u2 = new Ui(), d2 = [], p2 = [], m = [], f = [];
      for (let d3 = 0; d3 <= n; d3++) {
        const g = [], _ = d3 / n;
        let v = 0;
        0 === d3 && 0 === s ? v = 0.5 / e : d3 === n && o === Math.PI && (v = -0.5 / e);
        for (let n2 = 0; n2 <= e; n2++) {
          const o2 = n2 / e;
          h2.x = -t2 * Math.cos(i + o2 * r) * Math.sin(s + _ * a), h2.y = t2 * Math.cos(s + _ * a), h2.z = t2 * Math.sin(i + o2 * r) * Math.sin(s + _ * a), p2.push(h2.x, h2.y, h2.z), u2.copy(h2).normalize(), m.push(u2.x, u2.y, u2.z), f.push(o2 + v, 1 - _), g.push(l2++);
        }
        c2.push(g);
      }
      for (let t3 = 0; t3 < n; t3++) for (let i2 = 0; i2 < e; i2++) {
        const e2 = c2[t3][i2 + 1], r2 = c2[t3][i2], a2 = c2[t3 + 1][i2], l3 = c2[t3 + 1][i2 + 1];
        (0 !== t3 || s > 0) && d2.push(e2, r2, l3), (t3 !== n - 1 || o < Math.PI) && d2.push(r2, a2, l3);
      }
      this.setIndex(d2), this.setAttribute("position", new vs(p2, 3)), this.setAttribute("normal", new vs(m, 3)), this.setAttribute("uv", new vs(f, 2));
    }
    copy(t2) {
      return super.copy(t2), this.parameters = Object.assign({}, t2.parameters), this;
    }
    static fromJSON(t2) {
      return new _Zu(t2.radius, t2.widthSegments, t2.heightSegments, t2.phiStart, t2.phiLength, t2.thetaStart, t2.thetaLength);
    }
  };
  var Ju = class _Ju extends ou {
    constructor(t2 = 1, e = 0) {
      super([1, 1, 1, -1, -1, 1, -1, 1, -1, 1, -1, -1], [2, 1, 0, 0, 3, 2, 1, 3, 0, 2, 3, 1], t2, e), this.type = "TetrahedronGeometry", this.parameters = { radius: t2, detail: e };
    }
    static fromJSON(t2) {
      return new _Ju(t2.radius, t2.detail);
    }
  };
  var Ku = class _Ku extends As {
    constructor(t2 = 1, e = 0.4, n = 12, i = 48, r = 2 * Math.PI) {
      super(), this.type = "TorusGeometry", this.parameters = { radius: t2, tube: e, radialSegments: n, tubularSegments: i, arc: r }, n = Math.floor(n), i = Math.floor(i);
      const s = [], a = [], o = [], l2 = [], c2 = new Ui(), h2 = new Ui(), u2 = new Ui();
      for (let s2 = 0; s2 <= n; s2++) for (let d2 = 0; d2 <= i; d2++) {
        const p2 = d2 / i * r, m = s2 / n * Math.PI * 2;
        h2.x = (t2 + e * Math.cos(m)) * Math.cos(p2), h2.y = (t2 + e * Math.cos(m)) * Math.sin(p2), h2.z = e * Math.sin(m), a.push(h2.x, h2.y, h2.z), c2.x = t2 * Math.cos(p2), c2.y = t2 * Math.sin(p2), u2.subVectors(h2, c2).normalize(), o.push(u2.x, u2.y, u2.z), l2.push(d2 / i), l2.push(s2 / n);
      }
      for (let t3 = 1; t3 <= n; t3++) for (let e2 = 1; e2 <= i; e2++) {
        const n2 = (i + 1) * t3 + e2 - 1, r2 = (i + 1) * (t3 - 1) + e2 - 1, a2 = (i + 1) * (t3 - 1) + e2, o2 = (i + 1) * t3 + e2;
        s.push(n2, r2, o2), s.push(r2, a2, o2);
      }
      this.setIndex(s), this.setAttribute("position", new vs(a, 3)), this.setAttribute("normal", new vs(o, 3)), this.setAttribute("uv", new vs(l2, 2));
    }
    copy(t2) {
      return super.copy(t2), this.parameters = Object.assign({}, t2.parameters), this;
    }
    static fromJSON(t2) {
      return new _Ku(t2.radius, t2.tube, t2.radialSegments, t2.tubularSegments, t2.arc);
    }
  };
  var $u = class _$u extends As {
    constructor(t2 = 1, e = 0.4, n = 64, i = 8, r = 2, s = 3) {
      super(), this.type = "TorusKnotGeometry", this.parameters = { radius: t2, tube: e, tubularSegments: n, radialSegments: i, p: r, q: s }, n = Math.floor(n), i = Math.floor(i);
      const a = [], o = [], l2 = [], c2 = [], h2 = new Ui(), u2 = new Ui(), d2 = new Ui(), p2 = new Ui(), m = new Ui(), f = new Ui(), g = new Ui();
      for (let a2 = 0; a2 <= n; ++a2) {
        const v = a2 / n * r * Math.PI * 2;
        _(v, r, s, t2, d2), _(v + 0.01, r, s, t2, p2), f.subVectors(p2, d2), g.addVectors(p2, d2), m.crossVectors(f, g), g.crossVectors(m, f), m.normalize(), g.normalize();
        for (let t3 = 0; t3 <= i; ++t3) {
          const r2 = t3 / i * Math.PI * 2, s2 = -e * Math.cos(r2), p3 = e * Math.sin(r2);
          h2.x = d2.x + (s2 * g.x + p3 * m.x), h2.y = d2.y + (s2 * g.y + p3 * m.y), h2.z = d2.z + (s2 * g.z + p3 * m.z), o.push(h2.x, h2.y, h2.z), u2.subVectors(h2, d2).normalize(), l2.push(u2.x, u2.y, u2.z), c2.push(a2 / n), c2.push(t3 / i);
        }
      }
      for (let t3 = 1; t3 <= n; t3++) for (let e2 = 1; e2 <= i; e2++) {
        const n2 = (i + 1) * (t3 - 1) + (e2 - 1), r2 = (i + 1) * t3 + (e2 - 1), s2 = (i + 1) * t3 + e2, o2 = (i + 1) * (t3 - 1) + e2;
        a.push(n2, r2, o2), a.push(r2, s2, o2);
      }
      function _(t3, e2, n2, i2, r2) {
        const s2 = Math.cos(t3), a2 = Math.sin(t3), o2 = n2 / e2 * t3, l3 = Math.cos(o2);
        r2.x = i2 * (2 + l3) * 0.5 * s2, r2.y = i2 * (2 + l3) * a2 * 0.5, r2.z = i2 * Math.sin(o2) * 0.5;
      }
      this.setIndex(a), this.setAttribute("position", new vs(o, 3)), this.setAttribute("normal", new vs(l2, 3)), this.setAttribute("uv", new vs(c2, 2));
    }
    copy(t2) {
      return super.copy(t2), this.parameters = Object.assign({}, t2.parameters), this;
    }
    static fromJSON(t2) {
      return new _$u(t2.radius, t2.tube, t2.tubularSegments, t2.radialSegments, t2.p, t2.q);
    }
  };
  var Qu = class _Qu extends As {
    constructor(t2 = new Kh(new Ui(-1, -1, 0), new Ui(-1, 1, 0), new Ui(1, 1, 0)), e = 64, n = 1, i = 8, r = false) {
      super(), this.type = "TubeGeometry", this.parameters = { path: t2, tubularSegments: e, radius: n, radialSegments: i, closed: r };
      const s = t2.computeFrenetFrames(e, r);
      this.tangents = s.tangents, this.normals = s.normals, this.binormals = s.binormals;
      const a = new Ui(), o = new Ui(), l2 = new ti();
      let c2 = new Ui();
      const h2 = [], u2 = [], d2 = [], p2 = [];
      function m(r2) {
        c2 = t2.getPointAt(r2 / e, c2);
        const l3 = s.normals[r2], d3 = s.binormals[r2];
        for (let t3 = 0; t3 <= i; t3++) {
          const e2 = t3 / i * Math.PI * 2, r3 = Math.sin(e2), s2 = -Math.cos(e2);
          o.x = s2 * l3.x + r3 * d3.x, o.y = s2 * l3.y + r3 * d3.y, o.z = s2 * l3.z + r3 * d3.z, o.normalize(), u2.push(o.x, o.y, o.z), a.x = c2.x + n * o.x, a.y = c2.y + n * o.y, a.z = c2.z + n * o.z, h2.push(a.x, a.y, a.z);
        }
      }
      !function() {
        for (let t3 = 0; t3 < e; t3++) m(t3);
        m(false === r ? e : 0), function() {
          for (let t3 = 0; t3 <= e; t3++) for (let n2 = 0; n2 <= i; n2++) l2.x = t3 / e, l2.y = n2 / i, d2.push(l2.x, l2.y);
        }(), function() {
          for (let t3 = 1; t3 <= e; t3++) for (let e2 = 1; e2 <= i; e2++) {
            const n2 = (i + 1) * (t3 - 1) + (e2 - 1), r2 = (i + 1) * t3 + (e2 - 1), s2 = (i + 1) * t3 + e2, a2 = (i + 1) * (t3 - 1) + e2;
            p2.push(n2, r2, a2), p2.push(r2, s2, a2);
          }
        }();
      }(), this.setIndex(p2), this.setAttribute("position", new vs(h2, 3)), this.setAttribute("normal", new vs(u2, 3)), this.setAttribute("uv", new vs(d2, 2));
    }
    copy(t2) {
      return super.copy(t2), this.parameters = Object.assign({}, t2.parameters), this;
    }
    toJSON() {
      const t2 = super.toJSON();
      return t2.path = this.parameters.path.toJSON(), t2;
    }
    static fromJSON(t2) {
      return new _Qu(new Qh[t2.path.type]().fromJSON(t2.path), t2.tubularSegments, t2.radius, t2.radialSegments, t2.closed);
    }
  };
  var td = class extends As {
    constructor(t2 = null) {
      if (super(), this.type = "WireframeGeometry", this.parameters = { geometry: t2 }, null !== t2) {
        const e = [], n = /* @__PURE__ */ new Set(), i = new Ui(), r = new Ui();
        if (null !== t2.index) {
          const s = t2.attributes.position, a = t2.index;
          let o = t2.groups;
          0 === o.length && (o = [{ start: 0, count: a.count, materialIndex: 0 }]);
          for (let t3 = 0, l2 = o.length; t3 < l2; ++t3) {
            const l3 = o[t3], c2 = l3.start;
            for (let t4 = c2, o2 = c2 + l3.count; t4 < o2; t4 += 3) for (let o3 = 0; o3 < 3; o3++) {
              const l4 = a.getX(t4 + o3), c3 = a.getX(t4 + (o3 + 1) % 3);
              i.fromBufferAttribute(s, l4), r.fromBufferAttribute(s, c3), true === ed(i, r, n) && (e.push(i.x, i.y, i.z), e.push(r.x, r.y, r.z));
            }
          }
        } else {
          const s = t2.attributes.position;
          for (let t3 = 0, a = s.count / 3; t3 < a; t3++) for (let a2 = 0; a2 < 3; a2++) {
            const o = 3 * t3 + a2, l2 = 3 * t3 + (a2 + 1) % 3;
            i.fromBufferAttribute(s, o), r.fromBufferAttribute(s, l2), true === ed(i, r, n) && (e.push(i.x, i.y, i.z), e.push(r.x, r.y, r.z));
          }
        }
        this.setAttribute("position", new vs(e, 3));
      }
    }
    copy(t2) {
      return super.copy(t2), this.parameters = Object.assign({}, t2.parameters), this;
    }
  };
  function ed(t2, e, n) {
    const i = `${t2.x},${t2.y},${t2.z}-${e.x},${e.y},${e.z}`, r = `${e.x},${e.y},${e.z}-${t2.x},${t2.y},${t2.z}`;
    return true !== n.has(i) && true !== n.has(r) && (n.add(i), n.add(r), true);
  }
  var nd = Object.freeze({ __proto__: null, BoxGeometry: qs, CapsuleGeometry: iu, CircleGeometry: ru, ConeGeometry: au, CylinderGeometry: su, DodecahedronGeometry: lu, EdgesGeometry: pu, ExtrudeGeometry: Gu, IcosahedronGeometry: Xu, LatheGeometry: nu, OctahedronGeometry: ju, PlaneGeometry: ma, PolyhedronGeometry: ou, RingGeometry: qu, ShapeGeometry: Yu, SphereGeometry: Zu, TetrahedronGeometry: Ju, TorusGeometry: Ku, TorusKnotGeometry: $u, TubeGeometry: Qu, WireframeGeometry: td });
  var hd = class extends ts {
    constructor(t2) {
      super(), this.isMeshLambertMaterial = true, this.type = "MeshLambertMaterial", this.color = new Kr(16777215), this.map = null, this.lightMap = null, this.lightMapIntensity = 1, this.aoMap = null, this.aoMapIntensity = 1, this.emissive = new Kr(0), this.emissiveIntensity = 1, this.emissiveMap = null, this.bumpMap = null, this.bumpScale = 1, this.normalMap = null, this.normalMapType = 0, this.normalScale = new ti(1, 1), this.displacementMap = null, this.displacementScale = 1, this.displacementBias = 0, this.specularMap = null, this.alphaMap = null, this.envMap = null, this.combine = Z, this.reflectivity = 1, this.refractionRatio = 0.98, this.wireframe = false, this.wireframeLinewidth = 1, this.wireframeLinecap = "round", this.wireframeLinejoin = "round", this.flatShading = false, this.fog = true, this.setValues(t2);
    }
    copy(t2) {
      return super.copy(t2), this.color.copy(t2.color), this.map = t2.map, this.lightMap = t2.lightMap, this.lightMapIntensity = t2.lightMapIntensity, this.aoMap = t2.aoMap, this.aoMapIntensity = t2.aoMapIntensity, this.emissive.copy(t2.emissive), this.emissiveMap = t2.emissiveMap, this.emissiveIntensity = t2.emissiveIntensity, this.bumpMap = t2.bumpMap, this.bumpScale = t2.bumpScale, this.normalMap = t2.normalMap, this.normalMapType = t2.normalMapType, this.normalScale.copy(t2.normalScale), this.displacementMap = t2.displacementMap, this.displacementScale = t2.displacementScale, this.displacementBias = t2.displacementBias, this.specularMap = t2.specularMap, this.alphaMap = t2.alphaMap, this.envMap = t2.envMap, this.combine = t2.combine, this.reflectivity = t2.reflectivity, this.refractionRatio = t2.refractionRatio, this.wireframe = t2.wireframe, this.wireframeLinewidth = t2.wireframeLinewidth, this.wireframeLinecap = t2.wireframeLinecap, this.wireframeLinejoin = t2.wireframeLinejoin, this.flatShading = t2.flatShading, this.fog = t2.fog, this;
    }
  };
  function pd(t2, e, n) {
    return !t2 || !n && t2.constructor === e ? t2 : "number" == typeof e.BYTES_PER_ELEMENT ? new e(t2) : Array.prototype.slice.call(t2);
  }
  function md(t2) {
    return ArrayBuffer.isView(t2) && !(t2 instanceof DataView);
  }
  var xd = class {
    constructor(t2, e, n, i) {
      this.parameterPositions = t2, this._cachedIndex = 0, this.resultBuffer = void 0 !== i ? i : new e.constructor(n), this.sampleValues = e, this.valueSize = n, this.settings = null, this.DefaultSettings_ = {};
    }
    evaluate(t2) {
      const e = this.parameterPositions;
      let n = this._cachedIndex, i = e[n], r = e[n - 1];
      t: {
        e: {
          let s;
          n: {
            i: if (!(t2 < i)) {
              for (let s2 = n + 2; ; ) {
                if (void 0 === i) {
                  if (t2 < r) break i;
                  return n = e.length, this._cachedIndex = n, this.copySampleValue_(n - 1);
                }
                if (n === s2) break;
                if (r = i, i = e[++n], t2 < i) break e;
              }
              s = e.length;
              break n;
            }
            if (t2 >= r) break t;
            {
              const a = e[1];
              t2 < a && (n = 2, r = a);
              for (let s2 = n - 2; ; ) {
                if (void 0 === r) return this._cachedIndex = 0, this.copySampleValue_(0);
                if (n === s2) break;
                if (i = r, r = e[--n - 1], t2 >= r) break e;
              }
              s = n, n = 0;
            }
          }
          for (; n < s; ) {
            const i2 = n + s >>> 1;
            t2 < e[i2] ? s = i2 : n = i2 + 1;
          }
          if (i = e[n], r = e[n - 1], void 0 === r) return this._cachedIndex = 0, this.copySampleValue_(0);
          if (void 0 === i) return n = e.length, this._cachedIndex = n, this.copySampleValue_(n - 1);
        }
        this._cachedIndex = n, this.intervalChanged_(n, r, i);
      }
      return this.interpolate_(n, r, t2, i);
    }
    getSettings_() {
      return this.settings || this.DefaultSettings_;
    }
    copySampleValue_(t2) {
      const e = this.resultBuffer, n = this.sampleValues, i = this.valueSize, r = t2 * i;
      for (let t3 = 0; t3 !== i; ++t3) e[t3] = n[r + t3];
      return e;
    }
    interpolate_() {
      throw new Error("call to abstract method");
    }
    intervalChanged_() {
    }
  };
  var yd = class extends xd {
    constructor(t2, e, n, i) {
      super(t2, e, n, i), this._weightPrev = -0, this._offsetPrev = -0, this._weightNext = -0, this._offsetNext = -0, this.DefaultSettings_ = { endingStart: Ie, endingEnd: Ie };
    }
    intervalChanged_(t2, e, n) {
      const i = this.parameterPositions;
      let r = t2 - 2, s = t2 + 1, a = i[r], o = i[s];
      if (void 0 === a) switch (this.getSettings_().endingStart) {
        case Ue:
          r = t2, a = 2 * e - n;
          break;
        case Ne:
          r = i.length - 2, a = e + i[r] - i[r + 1];
          break;
        default:
          r = t2, a = n;
      }
      if (void 0 === o) switch (this.getSettings_().endingEnd) {
        case Ue:
          s = t2, o = 2 * n - e;
          break;
        case Ne:
          s = 1, o = n + i[1] - i[0];
          break;
        default:
          s = t2 - 1, o = e;
      }
      const l2 = 0.5 * (n - e), c2 = this.valueSize;
      this._weightPrev = l2 / (e - a), this._weightNext = l2 / (o - n), this._offsetPrev = r * c2, this._offsetNext = s * c2;
    }
    interpolate_(t2, e, n, i) {
      const r = this.resultBuffer, s = this.sampleValues, a = this.valueSize, o = t2 * a, l2 = o - a, c2 = this._offsetPrev, h2 = this._offsetNext, u2 = this._weightPrev, d2 = this._weightNext, p2 = (n - e) / (i - e), m = p2 * p2, f = m * p2, g = -u2 * f + 2 * u2 * m - u2 * p2, _ = (1 + u2) * f + (-1.5 - 2 * u2) * m + (-0.5 + u2) * p2 + 1, v = (-1 - d2) * f + (1.5 + d2) * m + 0.5 * p2, x = d2 * f - d2 * m;
      for (let t3 = 0; t3 !== a; ++t3) r[t3] = g * s[c2 + t3] + _ * s[l2 + t3] + v * s[o + t3] + x * s[h2 + t3];
      return r;
    }
  };
  var Md = class extends xd {
    constructor(t2, e, n, i) {
      super(t2, e, n, i);
    }
    interpolate_(t2, e, n, i) {
      const r = this.resultBuffer, s = this.sampleValues, a = this.valueSize, o = t2 * a, l2 = o - a, c2 = (n - e) / (i - e), h2 = 1 - c2;
      for (let t3 = 0; t3 !== a; ++t3) r[t3] = s[l2 + t3] * h2 + s[o + t3] * c2;
      return r;
    }
  };
  var Sd = class extends xd {
    constructor(t2, e, n, i) {
      super(t2, e, n, i);
    }
    interpolate_(t2) {
      return this.copySampleValue_(t2 - 1);
    }
  };
  var bd = class {
    constructor(t2, e, n, i) {
      if (void 0 === t2) throw new Error("THREE.KeyframeTrack: track name is undefined");
      if (void 0 === e || 0 === e.length) throw new Error("THREE.KeyframeTrack: no keyframes in track named " + t2);
      this.name = t2, this.times = pd(e, this.TimeBufferType), this.values = pd(n, this.ValueBufferType), this.setInterpolation(i || this.DefaultInterpolation);
    }
    static toJSON(t2) {
      const e = t2.constructor;
      let n;
      if (e.toJSON !== this.toJSON) n = e.toJSON(t2);
      else {
        n = { name: t2.name, times: pd(t2.times, Array), values: pd(t2.values, Array) };
        const e2 = t2.getInterpolation();
        e2 !== t2.DefaultInterpolation && (n.interpolation = e2);
      }
      return n.type = t2.ValueTypeName, n;
    }
    InterpolantFactoryMethodDiscrete(t2) {
      return new Sd(this.times, this.values, this.getValueSize(), t2);
    }
    InterpolantFactoryMethodLinear(t2) {
      return new Md(this.times, this.values, this.getValueSize(), t2);
    }
    InterpolantFactoryMethodSmooth(t2) {
      return new yd(this.times, this.values, this.getValueSize(), t2);
    }
    setInterpolation(t2) {
      let e;
      switch (t2) {
        case Ce:
          e = this.InterpolantFactoryMethodDiscrete;
          break;
        case Pe:
          e = this.InterpolantFactoryMethodLinear;
          break;
        case Le:
          e = this.InterpolantFactoryMethodSmooth;
      }
      if (void 0 === e) {
        const e2 = "unsupported interpolation for " + this.ValueTypeName + " keyframe track named " + this.name;
        if (void 0 === this.createInterpolant) {
          if (t2 === this.DefaultInterpolation) throw new Error(e2);
          this.setInterpolation(this.DefaultInterpolation);
        }
        return console.warn("THREE.KeyframeTrack:", e2), this;
      }
      return this.createInterpolant = e, this;
    }
    getInterpolation() {
      switch (this.createInterpolant) {
        case this.InterpolantFactoryMethodDiscrete:
          return Ce;
        case this.InterpolantFactoryMethodLinear:
          return Pe;
        case this.InterpolantFactoryMethodSmooth:
          return Le;
      }
    }
    getValueSize() {
      return this.values.length / this.times.length;
    }
    shift(t2) {
      if (0 !== t2) {
        const e = this.times;
        for (let n = 0, i = e.length; n !== i; ++n) e[n] += t2;
      }
      return this;
    }
    scale(t2) {
      if (1 !== t2) {
        const e = this.times;
        for (let n = 0, i = e.length; n !== i; ++n) e[n] *= t2;
      }
      return this;
    }
    trim(t2, e) {
      const n = this.times, i = n.length;
      let r = 0, s = i - 1;
      for (; r !== i && n[r] < t2; ) ++r;
      for (; -1 !== s && n[s] > e; ) --s;
      if (++s, 0 !== r || s !== i) {
        r >= s && (s = Math.max(s, 1), r = s - 1);
        const t3 = this.getValueSize();
        this.times = n.slice(r, s), this.values = this.values.slice(r * t3, s * t3);
      }
      return this;
    }
    validate() {
      let t2 = true;
      const e = this.getValueSize();
      e - Math.floor(e) != 0 && (console.error("THREE.KeyframeTrack: Invalid value size in track.", this), t2 = false);
      const n = this.times, i = this.values, r = n.length;
      0 === r && (console.error("THREE.KeyframeTrack: Track is empty.", this), t2 = false);
      let s = null;
      for (let e2 = 0; e2 !== r; e2++) {
        const i2 = n[e2];
        if ("number" == typeof i2 && isNaN(i2)) {
          console.error("THREE.KeyframeTrack: Time is not a valid number.", this, e2, i2), t2 = false;
          break;
        }
        if (null !== s && s > i2) {
          console.error("THREE.KeyframeTrack: Out of order keys.", this, e2, i2, s), t2 = false;
          break;
        }
        s = i2;
      }
      if (void 0 !== i && md(i)) for (let e2 = 0, n2 = i.length; e2 !== n2; ++e2) {
        const n3 = i[e2];
        if (isNaN(n3)) {
          console.error("THREE.KeyframeTrack: Value is not a valid number.", this, e2, n3), t2 = false;
          break;
        }
      }
      return t2;
    }
    optimize() {
      const t2 = this.times.slice(), e = this.values.slice(), n = this.getValueSize(), i = this.getInterpolation() === Le, r = t2.length - 1;
      let s = 1;
      for (let a = 1; a < r; ++a) {
        let r2 = false;
        const o = t2[a];
        if (o !== t2[a + 1] && (1 !== a || o !== t2[0])) if (i) r2 = true;
        else {
          const t3 = a * n, i2 = t3 - n, s2 = t3 + n;
          for (let a2 = 0; a2 !== n; ++a2) {
            const n2 = e[t3 + a2];
            if (n2 !== e[i2 + a2] || n2 !== e[s2 + a2]) {
              r2 = true;
              break;
            }
          }
        }
        if (r2) {
          if (a !== s) {
            t2[s] = t2[a];
            const i2 = a * n, r3 = s * n;
            for (let t3 = 0; t3 !== n; ++t3) e[r3 + t3] = e[i2 + t3];
          }
          ++s;
        }
      }
      if (r > 0) {
        t2[s] = t2[r];
        for (let t3 = r * n, i2 = s * n, a = 0; a !== n; ++a) e[i2 + a] = e[t3 + a];
        ++s;
      }
      return s !== t2.length ? (this.times = t2.slice(0, s), this.values = e.slice(0, s * n)) : (this.times = t2, this.values = e), this;
    }
    clone() {
      const t2 = this.times.slice(), e = this.values.slice(), n = new (0, this.constructor)(this.name, t2, e);
      return n.createInterpolant = this.createInterpolant, n;
    }
  };
  bd.prototype.TimeBufferType = Float32Array, bd.prototype.ValueBufferType = Float32Array, bd.prototype.DefaultInterpolation = Pe;
  var Ed = class extends bd {
  };
  Ed.prototype.ValueTypeName = "bool", Ed.prototype.ValueBufferType = Array, Ed.prototype.DefaultInterpolation = Ce, Ed.prototype.InterpolantFactoryMethodLinear = void 0, Ed.prototype.InterpolantFactoryMethodSmooth = void 0;
  var Td = class extends bd {
  };
  Td.prototype.ValueTypeName = "color";
  var wd = class extends bd {
  };
  wd.prototype.ValueTypeName = "number";
  var Ad = class extends xd {
    constructor(t2, e, n, i) {
      super(t2, e, n, i);
    }
    interpolate_(t2, e, n, i) {
      const r = this.resultBuffer, s = this.sampleValues, a = this.valueSize, o = (n - e) / (i - e);
      let l2 = t2 * a;
      for (let t3 = l2 + a; l2 !== t3; l2 += 4) Ii.slerpFlat(r, 0, s, l2 - a, s, l2, o);
      return r;
    }
  };
  var Rd = class extends bd {
    InterpolantFactoryMethodLinear(t2) {
      return new Ad(this.times, this.values, this.getValueSize(), t2);
    }
  };
  Rd.prototype.ValueTypeName = "quaternion", Rd.prototype.DefaultInterpolation = Pe, Rd.prototype.InterpolantFactoryMethodSmooth = void 0;
  var Cd = class extends bd {
  };
  Cd.prototype.ValueTypeName = "string", Cd.prototype.ValueBufferType = Array, Cd.prototype.DefaultInterpolation = Ce, Cd.prototype.InterpolantFactoryMethodLinear = void 0, Cd.prototype.InterpolantFactoryMethodSmooth = void 0;
  var Pd = class extends bd {
  };
  Pd.prototype.ValueTypeName = "vector";
  var Nd = class {
    constructor(t2, e, n) {
      const i = this;
      let r, s = false, a = 0, o = 0;
      const l2 = [];
      this.onStart = void 0, this.onLoad = t2, this.onProgress = e, this.onError = n, this.itemStart = function(t3) {
        o++, false === s && void 0 !== i.onStart && i.onStart(t3, a, o), s = true;
      }, this.itemEnd = function(t3) {
        a++, void 0 !== i.onProgress && i.onProgress(t3, a, o), a === o && (s = false, void 0 !== i.onLoad && i.onLoad());
      }, this.itemError = function(t3) {
        void 0 !== i.onError && i.onError(t3);
      }, this.resolveURL = function(t3) {
        return r ? r(t3) : t3;
      }, this.setURLModifier = function(t3) {
        return r = t3, this;
      }, this.addHandler = function(t3, e2) {
        return l2.push(t3, e2), this;
      }, this.removeHandler = function(t3) {
        const e2 = l2.indexOf(t3);
        return -1 !== e2 && l2.splice(e2, 2), this;
      }, this.getHandler = function(t3) {
        for (let e2 = 0, n2 = l2.length; e2 < n2; e2 += 2) {
          const n3 = l2[e2], i2 = l2[e2 + 1];
          if (n3.global && (n3.lastIndex = 0), n3.test(t3)) return i2;
        }
        return null;
      };
    }
  };
  var Dd = new Nd();
  var Od = class {
    constructor(t2) {
      this.manager = void 0 !== t2 ? t2 : Dd, this.crossOrigin = "anonymous", this.withCredentials = false, this.path = "", this.resourcePath = "", this.requestHeader = {};
    }
    load() {
    }
    loadAsync(t2, e) {
      const n = this;
      return new Promise(function(i, r) {
        n.load(t2, i, e, r);
      });
    }
    parse() {
    }
    setCrossOrigin(t2) {
      return this.crossOrigin = t2, this;
    }
    setWithCredentials(t2) {
      return this.withCredentials = t2, this;
    }
    setPath(t2) {
      return this.path = t2, this;
    }
    setResourcePath(t2) {
      return this.resourcePath = t2, this;
    }
    setRequestHeader(t2) {
      return this.requestHeader = t2, this;
    }
  };
  Od.DEFAULT_MATERIAL_NAME = "__DEFAULT";
  var jd = class extends Nr {
    constructor(t2, e = 1) {
      super(), this.isLight = true, this.type = "Light", this.color = new Kr(t2), this.intensity = e;
    }
    dispose() {
    }
    copy(t2, e) {
      return super.copy(t2, e), this.color.copy(t2.color), this.intensity = t2.intensity, this;
    }
    toJSON(t2) {
      const e = super.toJSON(t2);
      return e.object.color = this.color.getHex(), e.object.intensity = this.intensity, void 0 !== this.groundColor && (e.object.groundColor = this.groundColor.getHex()), void 0 !== this.distance && (e.object.distance = this.distance), void 0 !== this.angle && (e.object.angle = this.angle), void 0 !== this.decay && (e.object.decay = this.decay), void 0 !== this.penumbra && (e.object.penumbra = this.penumbra), void 0 !== this.shadow && (e.object.shadow = this.shadow.toJSON()), e;
    }
  };
  var qd = class extends jd {
    constructor(t2, e, n) {
      super(t2, n), this.isHemisphereLight = true, this.type = "HemisphereLight", this.position.copy(Nr.DEFAULT_UP), this.updateMatrix(), this.groundColor = new Kr(e);
    }
    copy(t2, e) {
      return super.copy(t2, e), this.groundColor.copy(t2.groundColor), this;
    }
  };
  var Yd = new cr();
  var Zd = new Ui();
  var Jd = new Ui();
  var Kd = class {
    constructor(t2) {
      this.camera = t2, this.bias = 0, this.normalBias = 0, this.radius = 1, this.blurSamples = 8, this.mapSize = new ti(512, 512), this.map = null, this.mapPass = null, this.matrix = new cr(), this.autoUpdate = true, this.needsUpdate = false, this._frustum = new ua(), this._frameExtents = new ti(1, 1), this._viewportCount = 1, this._viewports = [new Ei(0, 0, 1, 1)];
    }
    getViewportCount() {
      return this._viewportCount;
    }
    getFrustum() {
      return this._frustum;
    }
    updateMatrices(t2) {
      const e = this.camera, n = this.matrix;
      Zd.setFromMatrixPosition(t2.matrixWorld), e.position.copy(Zd), Jd.setFromMatrixPosition(t2.target.matrixWorld), e.lookAt(Jd), e.updateMatrixWorld(), Yd.multiplyMatrices(e.projectionMatrix, e.matrixWorldInverse), this._frustum.setFromProjectionMatrix(Yd), n.set(0.5, 0, 0, 0.5, 0, 0.5, 0, 0.5, 0, 0, 0.5, 0.5, 0, 0, 0, 1), n.multiply(Yd);
    }
    getViewport(t2) {
      return this._viewports[t2];
    }
    getFrameExtents() {
      return this._frameExtents;
    }
    dispose() {
      this.map && this.map.dispose(), this.mapPass && this.mapPass.dispose();
    }
    copy(t2) {
      return this.camera = t2.camera.clone(), this.bias = t2.bias, this.radius = t2.radius, this.mapSize.copy(t2.mapSize), this;
    }
    clone() {
      return new this.constructor().copy(this);
    }
    toJSON() {
      const t2 = {};
      return 0 !== this.bias && (t2.bias = this.bias), 0 !== this.normalBias && (t2.normalBias = this.normalBias), 1 !== this.radius && (t2.radius = this.radius), 512 === this.mapSize.x && 512 === this.mapSize.y || (t2.mapSize = this.mapSize.toArray()), t2.camera = this.camera.toJSON(false).object, delete t2.camera.matrix, t2;
    }
  };
  var tp = new cr();
  var ep = new Ui();
  var np = new Ui();
  var sp = class extends Kd {
    constructor() {
      super(new Ta(-5, 5, 5, -5, 0.5, 500)), this.isDirectionalLightShadow = true;
    }
  };
  var ap = class extends jd {
    constructor(t2, e) {
      super(t2, e), this.isDirectionalLight = true, this.type = "DirectionalLight", this.position.copy(Nr.DEFAULT_UP), this.updateMatrix(), this.target = new Nr(), this.shadow = new sp();
    }
    dispose() {
      this.shadow.dispose();
    }
    copy(t2) {
      return super.copy(t2), this.target = t2.target.clone(), this.shadow = t2.shadow.clone(), this;
    }
  };
  var bp = new cr();
  var Ep = new cr();
  var Tp = new cr();
  var Cp = new Ui();
  var Pp = new Ii();
  var Lp = new Ui();
  var Ip = new Ui();
  var Dp = new Ui();
  var Op = new Ii();
  var Fp = new Ui();
  var Bp = new Ui();
  var kp = "\\[\\]\\.:\\/";
  var Gp = new RegExp("[" + kp + "]", "g");
  var Wp = "[^" + kp + "]";
  var Xp = "[^" + kp.replace("\\.", "") + "]";
  var jp = new RegExp("^" + /((?:WC+[\/:])*)/.source.replace("WC", Wp) + /(WCOD+)?/.source.replace("WCOD", Xp) + /(?:\.(WC+)(?:\[(.+)\])?)?/.source.replace("WC", Wp) + /\.(WC+)(?:\[(.+)\])?/.source.replace("WC", Wp) + "$");
  var qp = ["material", "materials", "bones", "map"];
  var Yp = class _Yp {
    constructor(t2, e, n) {
      this.path = e, this.parsedPath = n || _Yp.parseTrackName(e), this.node = _Yp.findNode(t2, this.parsedPath.nodeName), this.rootNode = t2, this.getValue = this._getValue_unbound, this.setValue = this._setValue_unbound;
    }
    static create(t2, e, n) {
      return t2 && t2.isAnimationObjectGroup ? new _Yp.Composite(t2, e, n) : new _Yp(t2, e, n);
    }
    static sanitizeNodeName(t2) {
      return t2.replace(/\s/g, "_").replace(Gp, "");
    }
    static parseTrackName(t2) {
      const e = jp.exec(t2);
      if (null === e) throw new Error("PropertyBinding: Cannot parse trackName: " + t2);
      const n = { nodeName: e[2], objectName: e[3], objectIndex: e[4], propertyName: e[5], propertyIndex: e[6] }, i = n.nodeName && n.nodeName.lastIndexOf(".");
      if (void 0 !== i && -1 !== i) {
        const t3 = n.nodeName.substring(i + 1);
        -1 !== qp.indexOf(t3) && (n.nodeName = n.nodeName.substring(0, i), n.objectName = t3);
      }
      if (null === n.propertyName || 0 === n.propertyName.length) throw new Error("PropertyBinding: can not parse propertyName from trackName: " + t2);
      return n;
    }
    static findNode(t2, e) {
      if (void 0 === e || "" === e || "." === e || -1 === e || e === t2.name || e === t2.uuid) return t2;
      if (t2.skeleton) {
        const n = t2.skeleton.getBoneByName(e);
        if (void 0 !== n) return n;
      }
      if (t2.children) {
        const n = function(t3) {
          for (let i2 = 0; i2 < t3.length; i2++) {
            const r = t3[i2];
            if (r.name === e || r.uuid === e) return r;
            const s = n(r.children);
            if (s) return s;
          }
          return null;
        }, i = n(t2.children);
        if (i) return i;
      }
      return null;
    }
    _getValue_unavailable() {
    }
    _setValue_unavailable() {
    }
    _getValue_direct(t2, e) {
      t2[e] = this.targetObject[this.propertyName];
    }
    _getValue_array(t2, e) {
      const n = this.resolvedProperty;
      for (let i = 0, r = n.length; i !== r; ++i) t2[e++] = n[i];
    }
    _getValue_arrayElement(t2, e) {
      t2[e] = this.resolvedProperty[this.propertyIndex];
    }
    _getValue_toArray(t2, e) {
      this.resolvedProperty.toArray(t2, e);
    }
    _setValue_direct(t2, e) {
      this.targetObject[this.propertyName] = t2[e];
    }
    _setValue_direct_setNeedsUpdate(t2, e) {
      this.targetObject[this.propertyName] = t2[e], this.targetObject.needsUpdate = true;
    }
    _setValue_direct_setMatrixWorldNeedsUpdate(t2, e) {
      this.targetObject[this.propertyName] = t2[e], this.targetObject.matrixWorldNeedsUpdate = true;
    }
    _setValue_array(t2, e) {
      const n = this.resolvedProperty;
      for (let i = 0, r = n.length; i !== r; ++i) n[i] = t2[e++];
    }
    _setValue_array_setNeedsUpdate(t2, e) {
      const n = this.resolvedProperty;
      for (let i = 0, r = n.length; i !== r; ++i) n[i] = t2[e++];
      this.targetObject.needsUpdate = true;
    }
    _setValue_array_setMatrixWorldNeedsUpdate(t2, e) {
      const n = this.resolvedProperty;
      for (let i = 0, r = n.length; i !== r; ++i) n[i] = t2[e++];
      this.targetObject.matrixWorldNeedsUpdate = true;
    }
    _setValue_arrayElement(t2, e) {
      this.resolvedProperty[this.propertyIndex] = t2[e];
    }
    _setValue_arrayElement_setNeedsUpdate(t2, e) {
      this.resolvedProperty[this.propertyIndex] = t2[e], this.targetObject.needsUpdate = true;
    }
    _setValue_arrayElement_setMatrixWorldNeedsUpdate(t2, e) {
      this.resolvedProperty[this.propertyIndex] = t2[e], this.targetObject.matrixWorldNeedsUpdate = true;
    }
    _setValue_fromArray(t2, e) {
      this.resolvedProperty.fromArray(t2, e);
    }
    _setValue_fromArray_setNeedsUpdate(t2, e) {
      this.resolvedProperty.fromArray(t2, e), this.targetObject.needsUpdate = true;
    }
    _setValue_fromArray_setMatrixWorldNeedsUpdate(t2, e) {
      this.resolvedProperty.fromArray(t2, e), this.targetObject.matrixWorldNeedsUpdate = true;
    }
    _getValue_unbound(t2, e) {
      this.bind(), this.getValue(t2, e);
    }
    _setValue_unbound(t2, e) {
      this.bind(), this.setValue(t2, e);
    }
    bind() {
      let t2 = this.node;
      const e = this.parsedPath, n = e.objectName, i = e.propertyName;
      let r = e.propertyIndex;
      if (t2 || (t2 = _Yp.findNode(this.rootNode, e.nodeName), this.node = t2), this.getValue = this._getValue_unavailable, this.setValue = this._setValue_unavailable, !t2) return void console.warn("THREE.PropertyBinding: No target node found for track: " + this.path + ".");
      if (n) {
        let i2 = e.objectIndex;
        switch (n) {
          case "materials":
            if (!t2.material) return void console.error("THREE.PropertyBinding: Can not bind to material as node does not have a material.", this);
            if (!t2.material.materials) return void console.error("THREE.PropertyBinding: Can not bind to material.materials as node.material does not have a materials array.", this);
            t2 = t2.material.materials;
            break;
          case "bones":
            if (!t2.skeleton) return void console.error("THREE.PropertyBinding: Can not bind to bones as node does not have a skeleton.", this);
            t2 = t2.skeleton.bones;
            for (let e2 = 0; e2 < t2.length; e2++) if (t2[e2].name === i2) {
              i2 = e2;
              break;
            }
            break;
          case "map":
            if ("map" in t2) {
              t2 = t2.map;
              break;
            }
            if (!t2.material) return void console.error("THREE.PropertyBinding: Can not bind to material as node does not have a material.", this);
            if (!t2.material.map) return void console.error("THREE.PropertyBinding: Can not bind to material.map as node.material does not have a map.", this);
            t2 = t2.material.map;
            break;
          default:
            if (void 0 === t2[n]) return void console.error("THREE.PropertyBinding: Can not bind to objectName of node undefined.", this);
            t2 = t2[n];
        }
        if (void 0 !== i2) {
          if (void 0 === t2[i2]) return void console.error("THREE.PropertyBinding: Trying to bind to objectIndex of objectName, but is undefined.", this, t2);
          t2 = t2[i2];
        }
      }
      const s = t2[i];
      if (void 0 === s) {
        const n2 = e.nodeName;
        return void console.error("THREE.PropertyBinding: Trying to update property for track: " + n2 + "." + i + " but it wasn't found.", t2);
      }
      let a = this.Versioning.None;
      this.targetObject = t2, void 0 !== t2.needsUpdate ? a = this.Versioning.NeedsUpdate : void 0 !== t2.matrixWorldNeedsUpdate && (a = this.Versioning.MatrixWorldNeedsUpdate);
      let o = this.BindingType.Direct;
      if (void 0 !== r) {
        if ("morphTargetInfluences" === i) {
          if (!t2.geometry) return void console.error("THREE.PropertyBinding: Can not bind to morphTargetInfluences because node does not have a geometry.", this);
          if (!t2.geometry.morphAttributes) return void console.error("THREE.PropertyBinding: Can not bind to morphTargetInfluences because node does not have a geometry.morphAttributes.", this);
          void 0 !== t2.morphTargetDictionary[r] && (r = t2.morphTargetDictionary[r]);
        }
        o = this.BindingType.ArrayElement, this.resolvedProperty = s, this.propertyIndex = r;
      } else void 0 !== s.fromArray && void 0 !== s.toArray ? (o = this.BindingType.HasFromToArray, this.resolvedProperty = s) : Array.isArray(s) ? (o = this.BindingType.EntireArray, this.resolvedProperty = s) : this.propertyName = i;
      this.getValue = this.GetterByBindingType[o], this.setValue = this.SetterByBindingTypeAndVersioning[o][a];
    }
    unbind() {
      this.node = null, this.getValue = this._getValue_unbound, this.setValue = this._setValue_unbound;
    }
  };
  Yp.Composite = class {
    constructor(t2, e, n) {
      const i = n || Yp.parseTrackName(e);
      this._targetGroup = t2, this._bindings = t2.subscribe_(e, i);
    }
    getValue(t2, e) {
      this.bind();
      const n = this._targetGroup.nCachedObjects_, i = this._bindings[n];
      void 0 !== i && i.getValue(t2, e);
    }
    setValue(t2, e) {
      const n = this._bindings;
      for (let i = this._targetGroup.nCachedObjects_, r = n.length; i !== r; ++i) n[i].setValue(t2, e);
    }
    bind() {
      const t2 = this._bindings;
      for (let e = this._targetGroup.nCachedObjects_, n = t2.length; e !== n; ++e) t2[e].bind();
    }
    unbind() {
      const t2 = this._bindings;
      for (let e = this._targetGroup.nCachedObjects_, n = t2.length; e !== n; ++e) t2[e].unbind();
    }
  }, Yp.prototype.BindingType = { Direct: 0, EntireArray: 1, ArrayElement: 2, HasFromToArray: 3 }, Yp.prototype.Versioning = { None: 0, NeedsUpdate: 1, MatrixWorldNeedsUpdate: 2 }, Yp.prototype.GetterByBindingType = [Yp.prototype._getValue_direct, Yp.prototype._getValue_array, Yp.prototype._getValue_arrayElement, Yp.prototype._getValue_toArray], Yp.prototype.SetterByBindingTypeAndVersioning = [[Yp.prototype._setValue_direct, Yp.prototype._setValue_direct_setNeedsUpdate, Yp.prototype._setValue_direct_setMatrixWorldNeedsUpdate], [Yp.prototype._setValue_array, Yp.prototype._setValue_array_setNeedsUpdate, Yp.prototype._setValue_array_setMatrixWorldNeedsUpdate], [Yp.prototype._setValue_arrayElement, Yp.prototype._setValue_arrayElement_setNeedsUpdate, Yp.prototype._setValue_arrayElement_setMatrixWorldNeedsUpdate], [Yp.prototype._setValue_fromArray, Yp.prototype._setValue_fromArray_setNeedsUpdate, Yp.prototype._setValue_fromArray_setMatrixWorldNeedsUpdate]];
  var Kp = new Float32Array(1);
  var cm = new ti();
  var um = new Ui();
  var dm = new Ui();
  var mm = new Ui();
  var gm = new Ui();
  var _m = new cr();
  var vm = new cr();
  var Sm = new Ui();
  var bm = new Kr();
  var Em = new Kr();
  var Rm = new Ui();
  var Cm = new Ui();
  var Pm = new Ui();
  var Im = new Ui();
  var Um = new Qs();
  var Om = new Oi();
  var Hm = new Ui();
  "undefined" != typeof __THREE_DEVTOOLS__ && __THREE_DEVTOOLS__.dispatchEvent(new CustomEvent("register", { detail: { revision: t } })), "undefined" != typeof window && (window.__THREE__ ? console.warn("WARNING: Multiple instances of Three.js being imported.") : window.__THREE__ = t);

  // preview/viewer.js
  var renderer;
  function sharedRenderer() {
    if (!renderer) {
      renderer = new Jl({
        alpha: true,
        antialias: true,
        powerPreference: "low-power"
      });
      renderer.setClearColor(0, 0);
    }
    return renderer;
  }
  async function textureFromBlob(blob, signal) {
    const image = new Image();
    const objectUrl = URL.createObjectURL(blob);
    try {
      image.src = objectUrl;
      await image.decode();
      signal.throwIfAborted();
      const texture = new bi(image);
      texture.colorSpace = qe;
      texture.magFilter = gt;
      texture.minFilter = _t;
      texture.flipY = true;
      texture.needsUpdate = true;
      return texture;
    } finally {
      URL.revokeObjectURL(objectUrl);
    }
  }
  function createSceneView(canvas2, model, release) {
    const gl2 = sharedRenderer();
    const context = canvas2.getContext("2d");
    const scene = new tc();
    const mesh = new Wl();
    mesh.add(model);
    const bounds = new Oi().setFromObject(model);
    bounds.getCenter(mesh.position).negate();
    scene.add(mesh, new qd(16775920, 13885421, 2));
    const sunlight = new ap(16774629, 1.65);
    sunlight.position.set(-4, 8, 5);
    scene.add(sunlight);
    const size = bounds.getSize(new Ui());
    const radius = Math.max(size.length() / 2, 0.01);
    const camera = new Ta(
      -1,
      1,
      1,
      -1,
      radius * 0.01,
      radius * 8
    );
    const initialYaw = Math.PI / 4;
    const initialPitch = Math.PI / 7;
    let yaw = initialYaw, pitch = initialPitch, zoom = 1;
    function draw2() {
      const scale = Math.min(window.devicePixelRatio || 1, 2);
      const width = Math.max(1, Math.round(canvas2.clientWidth * scale));
      const height = Math.max(1, Math.round(canvas2.clientHeight * scale));
      const aspect = width / height;
      const diagonal = (size.x + size.z) * Math.SQRT1_2;
      const span = Math.max(
        diagonal / aspect,
        diagonal * Math.sin(initialPitch) + size.y * Math.cos(initialPitch),
        0.01
      );
      const half = span * 0.58 / zoom;
      Object.assign(camera, {
        left: -half * aspect,
        right: half * aspect,
        top: half,
        bottom: -half
      });
      camera.position.set(
        Math.sin(yaw) * Math.cos(pitch),
        Math.sin(pitch),
        Math.cos(yaw) * Math.cos(pitch)
      ).multiplyScalar(radius * 3);
      camera.lookAt(0, 0, 0);
      camera.updateProjectionMatrix();
      if (gl2.domElement.width !== width || gl2.domElement.height !== height) {
        gl2.setSize(width, height, false);
      }
      gl2.render(scene, camera);
      if (canvas2.width !== width || canvas2.height !== height) {
        canvas2.width = width;
        canvas2.height = height;
      } else {
        context.clearRect(0, 0, width, height);
      }
      context.drawImage(gl2.domElement, 0, 0);
    }
    draw2();
    return {
      draw: draw2,
      dispose() {
        release();
        gl2.renderLists.dispose();
      },
      rotate(dx, dy) {
        yaw += dx;
        pitch = Qn.clamp(pitch + dy, -1.5, 1.5);
        draw2();
      },
      zoomBy(factor) {
        zoom = Qn.clamp(zoom * factor, 0.25, 6);
        draw2();
      },
      reset() {
        yaw = initialYaw;
        pitch = initialPitch;
        zoom = 1;
        draw2();
      }
    };
  }

  // preview/local-building.js
  var sides = ["east", "west", "up", "down", "south", "north"];
  var colors = {
    Wood: 11436115,
    Stone: 9999243,
    Ceramic: 12023896,
    Glass: 10668238,
    Soil: 8874054,
    Plant: 8231262,
    Leaves: 7442780,
    Metal: 10987686,
    Liquid: 6986939,
    Snow: 15199981,
    Sand: 13614225,
    Brick: 10449243
  };
  var unit = new qs(1, 1, 1).translate(0.5, 0.5, 0.5);
  function transform(origin, angles, from, divisor) {
    const [x, y, z] = origin.map((n) => n / divisor);
    const rotation = new xr(
      ...angles.map(Qn.degToRad),
      "XYZ"
    );
    return new cr().makeTranslation(x, y, z).multiply(new cr().makeRotationFromEuler(rotation)).multiply(
      new cr().makeTranslation(
        from[0] / divisor - x,
        from[1] / divisor - y,
        from[2] / divisor - z
      )
    );
  }
  function shapeParts(shape, row) {
    const parts = [];
    let elements = 0;
    function visit(element, parent, depth) {
      if (++elements > 1024 || depth > 32) {
        throw new Error("Shape too complex");
      }
      const matrix = parent.clone().multiply(
        transform(
          element.rotationOrigin || [0, 0, 0],
          [
            element.rotationX || 0,
            element.rotationY || 0,
            element.rotationZ || 0
          ],
          element.from,
          16
        )
      );
      if (sides.some(
        (side) => element.faces?.[side] && element.faces[side].enabled !== false
      )) {
        const size = element.to.map((n, i) => (n - element.from[i]) / 16);
        parts.push({
          matrix: matrix.clone().scale(new Ui(...size)),
          faces: element.faces
        });
      }
      for (const child of element.children || []) {
        visit(child, matrix, depth + 1);
      }
    }
    const root = transform(
      [0.5, 0.5, 0.5],
      row.rotation || [0, 0, 0],
      [0, 0, 0],
      1
    );
    for (const element of shape.elements) {
      visit(element, root, 0);
    }
    return parts;
  }
  async function blockShape(row, assets2, cube, count) {
    if (!cube && row.shape && assets2) {
      try {
        const file = await assets2.find("shapes", row.shape);
        if (file && file.size <= 4 * 1024 * 1024) {
          const shape = JSON.parse((await file.text()).replace(/^\uFEFF/, ""));
          const parts = shapeParts(shape, row);
          if (parts.length && parts.length * count <= 15e4) {
            return { parts, shape };
          }
        }
      } catch {
      }
    }
    const boxes = cube || !row.boxes?.length ? [[0, 0, 0, 1, 1, 1]] : row.boxes;
    return {
      parts: boxes.map(([x, y, z, ex, ey, ez]) => ({
        matrix: new cr().makeTranslation(x, y, z).scale(new Ui(ex - x, ey - y, ez - z))
      })),
      shape: {}
    };
  }
  function instancesFor(data2) {
    const batches = /* @__PURE__ */ new Map();
    function add(id, instance, cube = false) {
      const key = id + (cube ? "-voxel" : "");
      if (!batches.has(key)) {
        batches.set(key, { row: data2.palette[id], cube, instances: [] });
      }
      batches.get(key).instances.push(instance);
    }
    const carved = /* @__PURE__ */ new Set();
    for (const carving of data2.chisels) {
      const { x, y, z } = carving.position;
      carved.add(y << 20 | z << 10 | x);
      for (const bits of carving.voxelCuboids) {
        const a = bits & 15, b = bits >>> 4 & 15, c2 = bits >>> 8 & 15;
        add(
          carving.blockIds[bits >>> 24],
          [
            x + a / 16,
            y + b / 16,
            z + c2 / 16,
            ((bits >>> 12 & 15) + 1 - a) / 16,
            ((bits >>> 16 & 15) + 1 - b) / 16,
            ((bits >>> 20 & 15) + 1 - c2) / 16
          ],
          true
        );
      }
    }
    data2.indices.forEach((index, i) => {
      const id = data2.blockIds[i];
      if (!carved.has(index) || data2.palette[id].fluid) {
        add(id, [index & 1023, index >>> 20, index >>> 10 & 1023, 1, 1, 1]);
      }
    });
    const thickness = 6e-3;
    const overlays = [
      [0, 0, -thickness, 1, 1, thickness],
      [1, 0, 0, thickness, 1, 1],
      [0, 0, 1, 1, 1, thickness],
      [-thickness, 0, 0, thickness, 1, 1],
      [0, 1, 0, 1, thickness, 1],
      [0, -thickness, 0, 1, thickness, 1]
    ];
    data2.decorIndices.forEach((index, i) => {
      const bits = data2.decorIds[i];
      const [dx, dy, dz, sx, sy, sz] = overlays[bits >>> 24];
      add(
        bits & 16777215,
        [
          (index & 1023) + dx,
          (index >>> 20) + dy,
          (index >>> 10 & 1023) + dz,
          sx,
          sy,
          sz
        ],
        true
      );
    });
    return batches.values();
  }
  function faceTexture(row, shape, face, side) {
    const textures = row.textures || {};
    const alias = face?.texture?.replace(/^#/, "");
    const vertical = side === "up" || side === "down";
    const axis = side === "north" || side === "south" ? "northsouth" : "westeast";
    const key = [
      alias,
      side,
      "sides",
      vertical ? "verticals" : "horizontals",
      vertical ? null : axis,
      "all"
    ].find((k) => k && textures[k]);
    return {
      path: textures[key] || shape.textures?.[alias] || Object.values(textures)[0],
      rotation: (face?.rotation || 0) + (row.textureRotations?.[key] || 0),
      size: shape.textureSizes?.[alias] || [
        shape.textureWidth || 16,
        shape.textureHeight || 16
      ]
    };
  }
  async function createLocalPreview(canvas2, data2, assets2, signal) {
    const group = new Wl();
    const resources = /* @__PURE__ */ new Set();
    const maps = /* @__PURE__ */ new Map();
    const materials = /* @__PURE__ */ new Map();
    const missing = /* @__PURE__ */ new Set();
    const dispose = () => resources.forEach((r) => r.dispose());
    async function materialFor(row, path) {
      let map;
      if (assets2 && path) {
        if (!maps.has(path)) {
          let texture;
          try {
            const file = await assets2.find("textures", path);
            texture = file && await textureFromBlob(file, signal);
          } catch {
            signal.throwIfAborted();
          }
          if (texture) {
            resources.add(texture);
          } else {
            missing.add(path);
          }
          maps.set(path, texture || null);
        }
        map = maps.get(path);
      }
      const key = (map ? path : "") + "|" + row.material;
      if (!materials.has(key)) {
        const transparent = row.material === "Glass" || row.fluid;
        const material = new hd({
          map: map || null,
          color: map ? 16777215 : colors[row.material] || 11905688,
          transparent: Boolean(transparent),
          opacity: transparent && !map ? 0.55 : 1,
          alphaTest: 0.15,
          side: p
        });
        materials.set(key, material);
        resources.add(material);
      }
      return materials.get(key);
    }
    try {
      for (const { row, cube, instances } of instancesFor(data2)) {
        signal.throwIfAborted();
        const { parts, shape } = await blockShape(
          row,
          assets2,
          cube,
          instances.length
        );
        signal.throwIfAborted();
        const buckets = /* @__PURE__ */ new Map();
        for (const part of parts) {
          for (const [i, side] of sides.entries()) {
            const face = part.faces?.[side];
            if (part.faces && (!face || face.enabled === false)) {
              continue;
            }
            const { path, rotation, size } = faceTexture(row, shape, face, side);
            const material = await materialFor(row, path);
            if (!buckets.has(material)) {
              buckets.set(material, { positions: [], uvs: [] });
            }
            const bucket = buckets.get(material);
            const [u0, v0, u1, v1] = face?.uv || [0, 0, ...size];
            const uvOrder = [
              [u0, v0],
              [u1, v0],
              [u1, v1],
              [u0, v1]
            ];
            const shift = (Math.round(rotation / 90) % 4 + 4) % 4;
            for (let j = 0; j < 6; j++) {
              const v = unit.index.getX(i * 6 + j);
              const point = new Ui().fromBufferAttribute(unit.attributes.position, v).applyMatrix4(part.matrix);
              bucket.positions.push(point.x, point.y, point.z);
              const [u2, w] = uvOrder[([0, 1, 3, 2][v % 4] + shift) % 4];
              bucket.uvs.push(u2 / size[0], 1 - w / size[1]);
            }
          }
        }
        for (const [material, { positions, uvs }] of buckets) {
          const geometry = new As();
          resources.add(geometry);
          geometry.setAttribute(
            "position",
            new vs(positions, 3)
          );
          geometry.setAttribute("uv", new vs(uvs, 2));
          geometry.computeVertexNormals();
          const mesh = new jc(
            geometry,
            material,
            instances.length
          );
          resources.add(mesh);
          const matrix = new cr();
          instances.forEach(([x, y, z, sx, sy, sz], i) => {
            mesh.setMatrixAt(
              i,
              matrix.makeScale(sx, sy, sz).setPosition(x, y, z)
            );
          });
          group.add(mesh);
        }
      }
      signal.throwIfAborted();
      return {
        ...createSceneView(canvas2, group, dispose),
        missingTextures: missing.size
      };
    } catch (error) {
      dispose();
      throw error;
    }
  }

  // preview/local-game-assets.js
  function firstMatch(names, pattern) {
    const [start, end] = pattern.split("*");
    return names.filter((name) => name.startsWith(start) && name.endsWith(end)).sort()[0];
  }
  function assetIndex(name, version, lookup) {
    const cache = /* @__PURE__ */ new Map();
    async function find(kind, reference) {
      if (typeof reference !== "string") {
        return null;
      }
      const [domain, path] = reference.includes(":") ? reference.split(":") : ["game", reference];
      if (!/^[\w-]+$/.test(domain) || !path || path.split("/").some((s) => !/^[\w.*-]+$/.test(s) || s === ".." || s === ".")) {
        return null;
      }
      const sources = domain === "game" ? ["survival", "creative", "game"] : [domain];
      const extension = kind === "textures" ? ".png" : ".json";
      for (const source of sources) {
        const key = `${source}/${kind}/${path}${extension}`;
        if (!cache.has(key)) {
          cache.set(key, lookup(key));
        }
        const file = await cache.get(key);
        if (file) {
          return file;
        }
      }
      return null;
    }
    return { name, version, find };
  }
  function assetsFromFiles(files) {
    const index = /* @__PURE__ */ new Map();
    const byDirectory = /* @__PURE__ */ new Map();
    const folder = files[0]?.webkitRelativePath.split("/")[0];
    const prefix = folder?.toLowerCase() === "assets" ? folder + "/" : folder + "/assets/";
    let version;
    for (const file of files) {
      if (!file.webkitRelativePath.startsWith(prefix)) {
        continue;
      }
      const path = file.webkitRelativePath.slice(prefix.length);
      if (/^version-[^/]+\.txt$/.test(path)) {
        version = path.slice(8, -4);
      }
      if (/^[^/]+\/(?:textures\/.+\.png|shapes\/.+\.json)$/i.test(path)) {
        index.set(path, file);
        const directory = path.slice(0, path.lastIndexOf("/"));
        if (!byDirectory.has(directory)) {
          byDirectory.set(directory, []);
        }
        byDirectory.get(directory).push(path);
      }
    }
    if (!index.size) {
      throw new Error("Missing game assets");
    }
    return assetIndex(folder, version, (path) => {
      const directory = path.slice(0, path.lastIndexOf("/"));
      const key = path.includes("*") ? firstMatch(byDirectory.get(directory) || [], path) : path;
      return index.get(key);
    });
  }

  // preview/preview.js
  var canvas = document.querySelector("#canvas");
  var status = document.querySelector("#status");
  var view;
  var data;
  var assets;
  var drag;
  async function draw() {
    view?.dispose();
    view = void 0;
    if (!data) return;
    const controller = new AbortController();
    try {
      view = await createLocalPreview(canvas, data, assets, controller.signal);
      status.textContent = `\u5C3A\u5BF8 ${data.dimensions.join(" \xD7 ")} \xB7 ${data.indices.length.toLocaleString()} \u4E2A\u65B9\u5757 \xB7 ${data.materials} \u79CD\u6750\u6599` + (assets ? `
\u8D44\u6E90\u76EE\u5F55 ${assets.name} \xB7 \u6E38\u620F\u7248\u672C ${assets.version || "\u672A\u8BC6\u522B"} \xB7 \u7F3A\u5931\u7EB9\u7406 ${view.missingTextures}` : "\n\u5C1A\u672A\u9009\u62E9\u6E38\u620F\u8D44\u6E90\uFF0C\u4F7F\u7528\u6750\u8D28\u989C\u8272\u9884\u89C8\u3002");
    } catch (error) {
      status.textContent = `\u9884\u89C8\u5931\u8D25\uFF1A${error.message}`;
    }
  }
  document.querySelector("#blueprint").addEventListener("change", async (event) => {
    try {
      data = JSON.parse(await event.target.files[0].text());
      document.querySelector("#title").textContent = data.name || "AI \u5EFA\u7B51\u84DD\u56FE\u9884\u89C8";
      await draw();
    } catch (error) {
      status.textContent = `\u84DD\u56FE\u6570\u636E\u65E0\u6548\uFF1A${error.message}`;
    }
  });
  document.querySelector("#assets").addEventListener("change", async (event) => {
    try {
      assets = assetsFromFiles(event.target.files);
      await draw();
    } catch {
      status.textContent = "\u8D44\u6E90\u76EE\u5F55\u65E0\u6548\uFF0C\u8BF7\u9009\u4E2D\u5305\u542B game\u3001survival \u7B49\u76EE\u5F55\u7684 assets \u6587\u4EF6\u5939\u3002";
    }
  });
  document.querySelector("#reset").addEventListener("click", () => view?.reset());
  document.querySelector("#zoomIn").addEventListener("click", () => view?.zoomBy(1.2));
  document.querySelector("#zoomOut").addEventListener("click", () => view?.zoomBy(1 / 1.2));
  canvas.addEventListener("pointerdown", (event) => {
    drag = [event.clientX, event.clientY];
    canvas.setPointerCapture(event.pointerId);
  });
  canvas.addEventListener("pointermove", (event) => {
    if (!drag || !view) return;
    view.rotate((event.clientX - drag[0]) * 8e-3, (drag[1] - event.clientY) * 8e-3);
    drag = [event.clientX, event.clientY];
  });
  canvas.addEventListener("pointerup", () => {
    drag = void 0;
  });
  canvas.addEventListener("wheel", (event) => {
    event.preventDefault();
    view?.zoomBy(event.deltaY < 0 ? 1.1 : 1 / 1.1);
  }, { passive: false });
  window.addEventListener("resize", () => view?.draw());
})();
/**
 * @license
 * Copyright 2010-2023 Three.js Authors
 * SPDX-License-Identifier: MIT
 */
