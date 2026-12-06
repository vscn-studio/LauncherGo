import { basename } from 'node:path'
import semver from 'semver'

export default {
  watch: ['./v*.zh-CN.md'],
  load(files) {
    return files.map(file => basename(file, '.zh-CN.md')).sort(semver.rcompare)
  }
}
